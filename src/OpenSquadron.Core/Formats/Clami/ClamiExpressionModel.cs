using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Follows the operand and operator stacks of the engine through one expression and finds where the engine's result
/// differs from that of C.
/// </summary>
/// <remarks>
/// A copy of the bookkeeping in <c>script_HandleControlFlow_516B91</c> and <c>script_ReduceStack_518E5D</c>, without
/// the values: an operator waits on the stack until the next one has a lower or the same level, and is applied only
/// when its two operands were pushed in the same parentheses. The parser calls it for each token of the expression in
/// their order. An index and an argument of a call are expressions of their own, with a model of their own.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
internal sealed class ClamiExpressionModel
{
    /// <summary>
    /// The most operands or operators the engine keeps at a time.
    /// </summary>
    public const int MaxStack = 14;

    /// <summary>
    /// The level of <c>? :</c>.
    /// </summary>
    public const int ConditionalLevel = 3;

    /// <summary>
    /// The level of the assignments.
    /// </summary>
    public const int AssignmentLevel = 2;

    private const int PrefixLevel = 14;

    private readonly List<ClamiWaitingOperand> operands = [];
    private readonly List<ClamiWaitingOperator> operators = [];
    private int scope;
    private int conditionals;
    private bool minusIsPrefix;
    private string? spreading;
    private string? next;
    private ClamiIssue? spread;

    /// <summary>
    /// Gets the first problem found, an error before a warning; null when the engine gives the result of C.
    /// </summary>
    public ClamiIssue? Problem { get; private set; }

    /// <summary>
    /// Adds a number, string, character, call, variable or element.
    /// </summary>
    /// <param name="offset">Where the operand is.</param>
    /// <param name="variable">The name of a variable or element; null for another operand.</param>
    public void AddOperand(int offset, string? variable)
    {
        ReportSpread();

        // The engine keeps a flag for ++ and one for -- up to the end of the expression, and applies them to every
        // variable it reads; -- wins.
        if (variable is not null && spreading is not null && spreading != next)
        {
            spread = new ClamiIssue(SlbSeverity.Warning, SlbCodes.IncrementSpreads, offset,
                $"The {spreading} before an earlier variable of the expression applies to '{variable}' too, unless " +
                "that is a constant.");
        }

        next = null;
        Push(offset, new ClamiWaitingOperand(scope, IsPlaceholder: false, IsVariable: variable is not null));
    }

    /// <summary>
    /// Adds <c>++</c> or <c>--</c> before an operand.
    /// </summary>
    public void AddIncrement(string op)
    {
        next = op;
        spreading = spreading == "--" ? spreading : op;
    }

    /// <summary>
    /// Adds <c>!</c>, <c>~</c>, <c>-</c> or <c>&amp;</c> before an operand.
    /// </summary>
    public void AddPrefix(int offset, string op)
    {
        Push(offset, new ClamiWaitingOperand(scope, IsPlaceholder: true, IsVariable: false));
        minusIsPrefix |= op is "-" or "&";
        AddOperator(offset, op, PrefixLevel, ClamiOperatorKind.Other, 0);
    }

    /// <summary>
    /// Adds an operator between two operands, other than those of a conditional expression.
    /// </summary>
    /// <param name="offset">Where the operator is.</param>
    /// <param name="op">The operator.</param>
    /// <param name="level">Its level; <see cref="LevelOf"/>.</param>
    public void AddBinary(int offset, string op, int level)
    {
        if (op == "=")
        {
            // The new value replaces the change of the target.
            spread = null;
        }

        ReportSpread();
        var kind = ClamiOperatorKind.Other;
        if (minusIsPrefix && op is "-=" or "&=")
        {
            Report(SlbSeverity.Error, SlbCodes.SyntaxError, offset,
                $"The engine reads the '{op[0]}' of this '{op}' as a prefix operator, because a prefix '-' or '&' " +
                "stands before it in the expression, and ends the script at the '='.");
        }
        else if (minusIsPrefix && op is "-" or "&")
        {
            Report(SlbSeverity.Warning, SlbCodes.DiffersFromC, offset,
                $"The engine reads this '{op}' as a prefix operator, because a prefix '-' or '&' stands before it in " +
                "the expression; what is left of it is lost. Put the first one behind a value, as in 0-a-b.");
            level = PrefixLevel;
            kind = op == "&" ? ClamiOperatorKind.Address : kind;
        }

        AddOperator(offset, op, level, kind, 0);
    }

    /// <summary>
    /// Adds the <c>?</c> of a conditional expression.
    /// </summary>
    /// <returns>The number of the conditional expression, for its <see cref="AddColon"/>.</returns>
    public int AddQuestion(int offset)
    {
        ++conditionals;
        AddOperator(offset, "?", ConditionalLevel, ClamiOperatorKind.Question, conditionals);
        return conditionals;
    }

    /// <summary>
    /// Adds the <c>:</c> of a conditional expression.
    /// </summary>
    public void AddColon(int offset, int conditional) =>
        AddOperator(offset, ":", ConditionalLevel, ClamiOperatorKind.Colon, conditional);

    /// <summary>
    /// Adds a <c>(</c> around a part of the expression.
    /// </summary>
    public void Open() => ++scope;

    /// <summary>
    /// Adds the <c>)</c> of an <see cref="Open"/>: the engine applies one waiting operator.
    /// </summary>
    public void Close()
    {
        --scope;
        if (CanApply())
        {
            Apply();
        }

        MoveTopToScope();
    }

    /// <summary>
    /// Ends the expression: the engine applies the waiting operators, as far as it can.
    /// </summary>
    public void End()
    {
        while (CanApply())
        {
            Apply();
        }

        ReportSpread();

        // A '?' left behind only leaves its condition, which has been used. Any other operator is lost.
        foreach (ClamiWaitingOperator op in operators.Where(o => o.Kind != ClamiOperatorKind.Question))
        {
            Report(SlbSeverity.Warning, SlbCodes.DiffersFromC, op.Offset,
                $"The engine does not apply this '{op.Text}': parentheses after it hold more than one operator that " +
                "waits at the ')', and only the last is applied. Put the inner operations in parentheses.");
        }
    }

    /// <summary>
    /// Returns the level of an operator between two operands, higher first; 0 for a token that is none.
    /// </summary>
    public static int LevelOf(string op) => op switch
    {
        "*" or "/" or "%" => 13,
        "+" or "-" => 12,
        "<<" or ">>" => 11,
        "<" or "<=" or ">" or ">=" => 10,
        "==" or "!=" => 9,
        "&" => 8,
        "^" => 7,
        "|" => 6,
        "&&" => 5,
        "||" => 4,
        "=" or "*=" or "/=" or "%=" or "+=" or "-=" or "<<=" or ">>=" or "&=" or "^=" or "|=" => AssignmentLevel,
        _ => 0,
    };

    private void AddOperator(int offset, string text, int level, ClamiOperatorKind kind, int conditional)
    {
        while (CanApply() && (level < operators[^1].Level
            || (level == operators[^1].Level && level > ConditionalLevel)))
        {
            Apply();
        }

        MoveTopToScope();
        operators.Add(new ClamiWaitingOperator(offset, text, level, kind, conditional));
        CheckSize(operators.Count, offset);
    }

    private void ReportSpread()
    {
        if (spread is not null)
        {
            Report(spread.Severity, spread.Code, spread.Offset, spread.Message);
            spread = null;
        }
    }

    private void Push(int offset, ClamiWaitingOperand operand)
    {
        operands.Add(operand);
        CheckSize(operands.Count, offset);
    }

    private void CheckSize(int count, int offset)
    {
        if (count > MaxStack)
        {
            Report(SlbSeverity.Error, SlbCodes.LimitExceeded, offset,
                $"The expression has more than {MaxStack} operands or operators that wait here; the engine ends the " +
                "script.");
        }
    }

    private bool CanApply() => operands.Count >= 2 && operands[^1].Scope == operands[^2].Scope;

    private void Apply()
    {
        ClamiWaitingOperator op = operators[^1];
        if (operands[^1].IsPlaceholder)
        {
            Report(SlbSeverity.Warning, SlbCodes.DiffersFromC, op.Offset,
                $"The engine applies only the last of several prefix operators; this '{op.Text}' has no effect. Put " +
                "the rest in parentheses.");
        }

        if (op.Kind == ClamiOperatorKind.Address && operands[^1] is { IsVariable: false, IsPlaceholder: false })
        {
            Report(SlbSeverity.Error, SlbCodes.VariableExpected, op.Offset,
                "The engine reads this '&' as the address of what follows, because a prefix '-' or '&' stands before " +
                "it in the expression, and ends the script: that is not a variable or an element.");
        }

        if (op.Kind == ClamiOperatorKind.Colon)
        {
            ClamiWaitingOperator? before = operators.Count > 1 ? operators[^2] : null;
            if (before?.Kind != ClamiOperatorKind.Question)
            {
                Report(SlbSeverity.Error, SlbCodes.MalformedConditional, op.Offset,
                    "The engine finds no '?' for this ':' and ends the script: another conditional expression or an " +
                    "operator that waits stands between them.");
            }
            else if (before.Conditional != op.Conditional)
            {
                Report(SlbSeverity.Warning, SlbCodes.DiffersFromC, op.Offset,
                    "The engine decides this ':' by the condition of the conditional expression between it and its " +
                    "'?', not by its own.");
            }
        }

        operators.RemoveAt(operators.Count - 1);
        operands.RemoveAt(operands.Count - 1);
        operands[^1] = new ClamiWaitingOperand(scope, IsPlaceholder: false, IsVariable: false);
    }

    private void MoveTopToScope()
    {
        if (operands.Count > 0)
        {
            operands[^1] = operands[^1] with { Scope = scope };
        }
    }

    private void Report(SlbSeverity severity, string code, int offset, string message)
    {
        if (Problem is null || (severity == SlbSeverity.Error && Problem.Severity != SlbSeverity.Error))
        {
            Problem = new ClamiIssue(severity, code, offset, message);
        }
    }
}
