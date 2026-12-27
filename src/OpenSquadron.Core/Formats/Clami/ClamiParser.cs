using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Parses the preprocessed code of a script into a <see cref="ClamiSyntaxTree"/> and reports what the engine rejects
/// or evaluates differently from C.
/// </summary>
/// <remarks>
/// Follows the grammar of the CLAMI document. The engine has no parser that builds a tree: the state machine of
/// <c>script_ExecuteStep_512FD0</c> compiles and runs the tokens as it reads them. After a statement with an error the
/// parser goes on at the next one. It expects matching brackets: with others the tree is only a guess.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md"/>
internal sealed class ClamiParser
{
    /// <summary>
    /// The most arguments of a call.
    /// </summary>
    public const int MaxArguments = 16;

    /// <summary>
    /// The deepest nesting of statements and expressions the parser follows, far beyond the 50 states of a script in
    /// the engine.
    /// </summary>
    public const int MaxNesting = 200;

    private static readonly HashSet<string> Types = new(StringComparer.Ordinal)
    {
        "char", "uchar", "short", "ushort", "long", "ulong", "int", "uint", "string", "pchar", "pshort", "plong",
        "pint", "#define",
    };

    private static readonly HashSet<string> StatementKeywords = new(StringComparer.Ordinal)
    {
        "for", "if", "while", "do", "return", "static", "public",
    };

    private readonly ClamiText text;
    private readonly byte[] code;
    private readonly List<ClamiToken> all;
    private readonly ClamiTokenRole[] roles;
    private readonly List<int> tokens = [];
    private readonly List<string> texts = [];
    private readonly int[] matches;
    private readonly int[] lexicalErrors;
    private readonly List<ClamiIssue> issues = [];
    private ClamiExpressionModel model = new();
    private int position;
    private int statementStart;
    private int depth;
    private int writes;
    private int reportedWrites;
    private bool failed;

    private ClamiParser(ClamiText text, byte[] code, List<ClamiToken> tokens, IEnumerable<ClamiIssue> lexicalIssues)
    {
        this.text = text;
        this.code = code;
        all = tokens;
        roles = new ClamiTokenRole[tokens.Count];
        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].Kind == ClamiTokenKind.Comment)
            {
                roles[i] = ClamiTokenRole.Comment;
            }
            else
            {
                this.tokens.Add(i);
                texts.Add(Windows1252.Decode(code.AsSpan(tokens[i].Start, tokens[i].Length)));
            }
        }

        matches = MatchBrackets();
        lexicalErrors = [.. lexicalIssues.Where(i => i.Severity == SlbSeverity.Error).Select(i => i.Offset)];
    }

    /// <summary>
    /// Gets the text of the current token; empty at the end of the code and after an error, so that every rule ends.
    /// </summary>
    private string Current => failed || position >= tokens.Count ? "" : texts[position];

    private ClamiTokenKind? CurrentKind =>
        failed || position >= tokens.Count ? null : all[tokens[position]].Kind;

    private bool AtEnd => position >= tokens.Count;

    /// <summary>
    /// Parses a script.
    /// </summary>
    /// <param name="text">The preprocessed code with its origins.</param>
    /// <param name="code">The bytes of the code.</param>
    /// <param name="tokens">The tokens of the code, from <see cref="ClamiLexer"/>.</param>
    /// <param name="lexicalIssues">What the lexer reported; an error in a statement with one is not reported again.
    /// </param>
    /// <param name="issues">Receives the problems found.</param>
    /// <returns>The tree.</returns>
    public static ClamiSyntaxTree Parse(
        ClamiText text,
        byte[] code,
        List<ClamiToken> tokens,
        IEnumerable<ClamiIssue> lexicalIssues,
        List<ClamiIssue> issues)
    {
        var parser = new ClamiParser(text, code, tokens, lexicalIssues);
        List<ClamiStatement> statements = parser.ParseStatements(parser.tokens.Count);
        if (statements.Count > 0 && FindOpenIf(statements[^1], enclosed: false) is ClamiIf openIf)
        {
            parser.issues.Add(new ClamiIssue(SlbSeverity.Warning, SlbCodes.OpenIfAtEnd, openIf.Span.Start,
                "This 'if' without 'else' is inside another statement and ends the code: the engine looks for the " +
                "'else' behind it and ends the script with an error. Put it in braces."));
        }

        issues.AddRange(parser.issues.OrderBy(i => i.Offset));
        return new ClamiSyntaxTree
        {
            Code = code,
            Tokens = [.. tokens.Select((t, i) => new ClamiSyntaxToken(t, parser.roles[i], text.Location(t.Start)))],
            Statements = statements,
        };
    }

    /// <summary>
    /// Finds an <c>if</c> without <c>else</c> that ends a statement and is not the statement itself. The engine
    /// accepts the end of the code there only when no other statement waits.
    /// </summary>
    private static ClamiIf? FindOpenIf(ClamiStatement statement, bool enclosed) => statement switch
    {
        ClamiIf { Else: null } open => enclosed ? open : FindOpenIf(open.Then, enclosed: true),
        ClamiIf { Else: ClamiStatement other } => FindOpenIf(other, enclosed: true),
        ClamiWhile loop => FindOpenIf(loop.Body, enclosed: true),
        ClamiFor loop => FindOpenIf(loop.Body, enclosed: true),
        _ => null,
    };

    /// <summary>
    /// Gives for each opening bracket the index of its closing one, or -1.
    /// </summary>
    private int[] MatchBrackets()
    {
        int[] result = new int[tokens.Count];
        Array.Fill(result, -1);
        var open = new Stack<int>();
        for (int i = 0; i < tokens.Count; i++)
        {
            if (texts[i] is "(" or "[" or "{")
            {
                open.Push(i);
            }
            else if (texts[i] is ")" or "]" or "}" && open.Count > 0)
            {
                result[open.Pop()] = i;
            }
        }

        return result;
    }

    // ---- Statements ----

    /// <summary>
    /// Parses statements up to a token; after an error it goes on at the next statement.
    /// </summary>
    private List<ClamiStatement> ParseStatements(int end)
    {
        var statements = new List<ClamiStatement>();
        int openIfs = 0;
        while (position < end)
        {
            if (openIfs > 0 && texts[position] == "else" && position + 1 < end)
            {
                // The 'else' of an 'if' that was skipped: its statement is parsed on its own.
                --openIfs;
                ++position;
            }
            else
            {
                openIfs = 0;
            }

            int start = position;
            ClamiStatement? statement = ParseStatement();
            if (failed)
            {
                Recover(start, end);
                openIfs += texts[start..position].Count(t => t == "if");
                statements.Add(new ClamiSkippedStatement(SpanFrom(start)));
            }
            else if (statement is not null)
            {
                statements.Add(statement);
            }
        }

        return statements;
    }

    /// <summary>
    /// Moves to the next statement after an error: behind the next <c>;</c> or block that is not in brackets of the
    /// statement, or in front of a keyword or type that can start a statement.
    /// </summary>
    private void Recover(int start, int end)
    {
        int error = Math.Max(position, start);
        int i = start;
        while (i < end)
        {
            string token = texts[i];
            if (i >= error && i > start && (StatementKeywords.Contains(token) || Types.Contains(token)))
            {
                break;
            }

            if (token is "(" or "[" or "{" && matches[i] >= 0)
            {
                i = matches[i] + 1;
                if (token == "{" && i > error)
                {
                    break;
                }

                continue;
            }

            ++i;
            if (token == ";" && i > error)
            {
                break;
            }
        }

        position = Math.Max(i, start + 1);
        failed = false;
    }

    /// <summary>
    /// Parses a statement; null after an error.
    /// </summary>
    private ClamiStatement? ParseStatement()
    {
        if (!Enter())
        {
            return null;
        }

        int start = position;
        statementStart = position;
        ClamiStatement? statement = null;
        switch (Current)
        {
            case "{":
                statement = ParseBlock();
                break;
            case ";" or ",":
                Take(ClamiTokenRole.Punctuation);
                statement = new ClamiEmptyStatement(SpanFrom(start));
                break;
            case "if":
                statement = ParseIf(start);
                break;
            case "while":
                statement = ParseWhile(start);
                break;
            case "do":
                statement = ParseDo(start);
                break;
            case "for":
                statement = ParseFor(start);
                break;
            case "return":
                statement = ParseReturn(start);
                break;
            case "else":
                Fail("The 'else' has no 'if' before it.");
                break;
            case "break" or "continue" or "goto" or "unsigned" or "signed":
                FailNotImplemented();
                break;
            case "static" or "public":
                statement = ParseDeclaration(start);
                break;
            case "#proc":
                // A statement of its own for the engine, which does nothing.
                Take(ClamiTokenRole.Keyword);
                statement = new ClamiEmptyStatement(SpanFrom(start));
                break;
            case "#include":
                SkipInclude();
                statement = new ClamiSkippedStatement(SpanFrom(start));
                break;
            default:
                statement = Types.Contains(Current) ? ParseDeclaration(start) : ParseExpressionStatement(start);
                break;
        }

        --depth;
        return statement;
    }

    /// <summary>
    /// Passes over an <c>#include</c> that the preprocessor reported and left in place, up to the end of its path.
    /// </summary>
    private void SkipInclude()
    {
        SlbLocation directive = text.Location(OffsetOf(position));
        bool inPath = true;
        for (++position; inPath && position < tokens.Count; ++position)
        {
            SlbLocation next = text.Location(OffsetOf(position));
            if (next.Line != directive.Line || next.Path != directive.Path)
            {
                return;
            }

            inPath = texts[position] != ">" && all[tokens[position]].Kind != ClamiTokenKind.StringLiteral;
        }
    }

    private ClamiBlock ParseBlock()
    {
        int start = position;
        int end = position < tokens.Count && matches[position] >= 0 ? matches[position] : tokens.Count;
        Expect("{");
        List<ClamiStatement> statements = failed ? [] : ParseStatements(end);
        Expect("}");
        return new ClamiBlock(SpanFrom(start), statements);
    }

    private ClamiIf ParseIf(int start)
    {
        ClamiExpression condition = ParseCondition("if");
        ClamiStatement then = ParseBody();
        ClamiStatement? other = null;
        if (Current == "else")
        {
            Take(ClamiTokenRole.Keyword);
            other = ParseBody();
        }

        return new ClamiIf(SpanFrom(start), condition, then, other);
    }

    private ClamiWhile ParseWhile(int start)
    {
        ClamiExpression condition = ParseCondition("while");
        ClamiStatement body = ParseBody();
        return new ClamiWhile(SpanFrom(start), condition, body);
    }

    private ClamiDo ParseDo(int start)
    {
        Take(ClamiTokenRole.Keyword);
        ClamiStatement body = ParseBody();
        ClamiExpression condition = ParseCondition("while");
        EndStatement();
        return new ClamiDo(SpanFrom(start), body, condition);
    }

    private ClamiFor ParseFor(int start)
    {
        Take(ClamiTokenRole.Keyword);
        Expect("(");
        List<ClamiExpression> initializers = ParseList(";");
        Expect(";");
        List<ClamiExpression> conditions = ParseList(";");
        Expect(";");
        int stepStart = position;
        List<ClamiExpression> steps = ParseList(")");
        if (steps.Count > 1 && !failed)
        {
            Report(SlbSeverity.Error, SlbCodes.ForStepList, stepStart,
                "The third part of a 'for' takes one expression: the compiled code ends the script at the comma.");
        }

        Expect(")");
        ClamiStatement body = ParseBody();
        return new ClamiFor(SpanFrom(start), initializers, conditions, steps, body);
    }

    private ClamiReturn ParseReturn(int start)
    {
        Take(ClamiTokenRole.Keyword);
        ClamiExpression value = ParseExpression();
        if (Current == ",")
        {
            Report(SlbSeverity.Warning, SlbCodes.CommaEndsStatement, position,
                "The ',' ends the 'return': it returns the value before it.");
            Take(ClamiTokenRole.Punctuation);
        }
        else
        {
            EndStatement();
        }

        return new ClamiReturn(SpanFrom(start), value);
    }

    private ClamiExpressionStatement ParseExpressionStatement(int start)
    {
        ClamiExpression expression = ParseExpression();
        bool comma = Current == ",";
        if (comma)
        {
            Take(ClamiTokenRole.Punctuation);
        }
        else
        {
            EndStatement();
        }

        return new ClamiExpressionStatement(SpanFrom(start), expression, comma);
    }

    /// <summary>
    /// Parses a keyword and the condition in parentheses after it.
    /// </summary>
    private ClamiExpression ParseCondition(string keyword)
    {
        if (Current != keyword)
        {
            FailExpected($"'{keyword}'");
        }

        Take(ClamiTokenRole.Keyword);
        Expect("(");
        ClamiExpression condition = ParseExpression();
        Expect(")");
        return condition;
    }

    /// <summary>
    /// Parses the statement that depends on an <c>if</c> or a loop.
    /// </summary>
    private ClamiStatement ParseBody()
    {
        int start = position;
        if (Current.Length == 0)
        {
            FailExpected("a statement");
        }

        ClamiStatement? body = ParseStatement();
        if (body is ClamiExpressionStatement { EndsWithComma: true })
        {
            Report(SlbSeverity.Warning, SlbCodes.CommaEndsStatement, position - 1,
                "The ',' ends the statement: what follows does not depend on the 'if' or loop. Use braces.");
        }

        return body ?? new ClamiEmptyStatement(SpanFrom(start));
    }

    private void EndStatement()
    {
        if (AtEnd && !failed)
        {
            if (HasLexicalError())
            {
                return;
            }

            int last = position - 1;
            Report(SlbSeverity.Warning, SlbCodes.LastSemicolonMissing, last,
                "The last statement has no ';': the engine carries out its calls only, not an assignment, and logs an " +
                "error.");
            return;
        }

        Expect(";");
    }

    // ---- Declarations ----

    private ClamiDeclaration ParseDeclaration(int start)
    {
        var modifier = ClamiModifier.None;
        if (Current is "static" or "public")
        {
            modifier = Current == "static" ? ClamiModifier.Static : ClamiModifier.Public;
            Take(ClamiTokenRole.Keyword);
        }

        string type = TakeType();
        var variables = new List<ClamiVariable>();
        ClamiProcedure? procedure = null;
        while (!failed)
        {
            int nameStart = position;
            string name = TakeName(
                position + 1 < tokens.Count && texts[position + 1] == "("
                    ? ClamiTokenRole.ProcedureDeclaration
                    : ClamiTokenRole.VariableDeclaration);
            ClamiSpan nameSpan = SpanFrom(nameStart);
            if (Current == "(")
            {
                procedure = ParseProcedure(nameStart, name, nameSpan);
                break;
            }

            variables.Add(ParseVariable(nameStart, name, nameSpan));
            if (Current != ",")
            {
                EndStatement();
                break;
            }

            Take(ClamiTokenRole.Punctuation);
        }

        return new ClamiDeclaration(SpanFrom(start), modifier, type, variables, procedure);
    }

    private ClamiVariable ParseVariable(int start, string name, ClamiSpan nameSpan)
    {
        ClamiExpression? size = null;
        List<ClamiExpression> initializers = [];
        if (Current == "[")
        {
            Take(ClamiTokenRole.Punctuation);
            size = ParseExpression();
            Expect("]");
        }

        if (Current == "=")
        {
            Take(ClamiTokenRole.Operator);
            if (size is null)
            {
                initializers.Add(ParseExpression());
            }
            else if (Current == "{")
            {
                Take(ClamiTokenRole.Punctuation);
                initializers = ParseList("}");
                Expect("}");
            }
            else if (CurrentKind == ClamiTokenKind.StringLiteral)
            {
                initializers.Add(ParseExpression());
            }
            else
            {
                FailExpected("'{' or a string as the value of an array");
            }
        }

        return new ClamiVariable(SpanFrom(start), name, nameSpan, size, initializers);
    }

    private ClamiProcedure ParseProcedure(int start, string name, ClamiSpan nameSpan)
    {
        var parameters = new List<ClamiParameter>();
        Expect("(");
        while (Current != ")" && !failed)
        {
            int parameterStart = position;
            string type = TakeType();
            int parameterNameStart = position;
            string parameter = TakeName(ClamiTokenRole.ParameterDeclaration);
            parameters.Add(new ClamiParameter(
                SpanFrom(parameterStart), type, parameter, SpanFrom(parameterNameStart)));
            if (Current != ",")
            {
                break;
            }

            Take(ClamiTokenRole.Punctuation);
            if (Current == ")")
            {
                FailExpected("a parameter");
            }
        }

        Expect(")");
        int bodyStart = position;
        ClamiBlock body = ParseBlock();
        if (!failed)
        {
            CheckProcedureEnd(bodyStart, position - 1);
        }

        return new ClamiProcedure(SpanFrom(start), name, nameSpan, parameters, body);
    }

    /// <summary>
    /// Finds the end of a procedure as the engine does, with the braces and comment marks in its strings and
    /// characters, and compares it with the real one.
    /// </summary>
    private void CheckProcedureEnd(int first, int last)
    {
        int literal = -1;
        for (int i = first; i <= last && literal < 0; i++)
        {
            if (all[tokens[i]].Kind is ClamiTokenKind.StringLiteral or ClamiTokenKind.CharacterLiteral
                && (texts[i].AsSpan().IndexOfAny('{', '}') >= 0
                    || texts[i].Contains("//", StringComparison.Ordinal)
                    || texts[i].Contains("/*", StringComparison.Ordinal)))
            {
                literal = i;
            }
        }

        if (literal >= 0 && !EndsForTheEngineAt(all[tokens[first]].Start, all[tokens[last]].Start))
        {
            Report(SlbSeverity.Error, SlbCodes.ProcedureEndMoved, literal,
                "The engine looks for the end of the procedure without regard to strings: the braces or comment marks " +
                "in this literal move it.");
        }
    }

    /// <summary>
    /// Returns whether <c>script_ParseMiscBlock_51A05B</c> ends a procedure at a brace.
    /// </summary>
    /// <param name="first">The offset of the opening brace.</param>
    /// <param name="last">The offset of the closing brace.</param>
    private bool EndsForTheEngineAt(int first, int last)
    {
        int braces = 0;
        for (int i = first; i <= last; i++)
        {
            if (code[i] == '/' && i < last && code[i + 1] is (byte)'/' or (byte)'*')
            {
                bool line = code[i + 1] == '/';
                int length = line
                    ? code.AsSpan((i + 2)..last).IndexOfAny((byte)'\r', (byte)'\n')
                    : code.AsSpan((i + 2)..last).IndexOf("*/"u8);
                if (length < 0)
                {
                    return false;
                }

                i += length + (line ? 2 : 3);
            }
            else if (code[i] == '{')
            {
                ++braces;
            }
            else if (code[i] == '}' && --braces == 0)
            {
                return i == last;
            }
        }

        return false;
    }

    private string TakeType()
    {
        string type = Current;
        if (type is "unsigned" or "signed")
        {
            FailNotImplemented();
        }
        else if (!Types.Contains(type))
        {
            FailExpected("a type");
        }

        Take(ClamiTokenRole.Type);
        return type;
    }

    private string TakeName(ClamiTokenRole role)
    {
        string name = Current;
        if (CurrentKind != ClamiTokenKind.Identifier)
        {
            FailExpected("a name");
        }

        Take(role);
        return name;
    }

    // ---- Expressions ----

    /// <summary>
    /// Parses expressions separated by commas, up to a closing token.
    /// </summary>
    private List<ClamiExpression> ParseList(string end)
    {
        var list = new List<ClamiExpression>();
        do
        {
            if (list.Count > 0)
            {
                Take(ClamiTokenRole.Punctuation);
            }

            list.Add(ParseExpression());
        }
        while (Current == ",");

        if (!failed && Current != end)
        {
            FailExpected($"',' or '{end}'");
        }

        return list is [ClamiEmptyExpression] ? [] : list;
    }

    /// <summary>
    /// Parses a whole expression, which may be left out, and follows the engine's stacks through it.
    /// </summary>
    private ClamiExpression ParseExpression()
    {
        int start = position;
        if (Current is "," or ";" or ")" or "]" or "}")
        {
            return new ClamiEmptyExpression(SpanFrom(start));
        }

        ClamiExpressionModel outer = model;
        model = new ClamiExpressionModel();
        ClamiExpression expression = ParseAssignment();
        if (!failed)
        {
            model.End();
            if (model.Problem is ClamiIssue problem)
            {
                issues.Add(problem);
            }
        }

        model = outer;
        return expression;
    }

    private ClamiExpression ParseAssignment()
    {
        int start = position;
        if (!Enter())
        {
            return new ClamiEmptyExpression(SpanFrom(start));
        }

        ClamiExpression left = ParseConditional();
        if (ClamiExpressionModel.LevelOf(Current) == ClamiExpressionModel.AssignmentLevel)
        {
            if (!IsVariable(left))
            {
                Report(SlbSeverity.Error, SlbCodes.VariableExpected, position,
                    $"The left side of '{Current}' is not a variable or an element.");
            }

            string op = TakeBinary(ClamiExpressionModel.AssignmentLevel);
            ++writes;
            ClamiExpression value = ParseAssignment();
            left = new ClamiAssignment(SpanFrom(start), op, left, value);
        }

        --depth;
        return left;
    }

    private ClamiExpression ParseConditional()
    {
        int start = position;
        ClamiExpression condition = ParseBinary(ClamiExpressionModel.ConditionalLevel + 1);
        if (Current != "?")
        {
            return condition;
        }

        int question = position;
        int conditional = model.AddQuestion(OffsetOf(position));
        Take(ClamiTokenRole.Operator);
        int before = writes;
        ClamiExpression whenTrue = ParseAssignment();
        if (Current == ":")
        {
            model.AddColon(OffsetOf(position), conditional);
            Take(ClamiTokenRole.Operator);
        }
        else
        {
            FailExpected("':'");
        }

        if (!Enter())
        {
            return condition;
        }

        ClamiExpression whenFalse = ParseConditional();
        --depth;
        WarnAlwaysEvaluated(before, question, "both sides of '? :'");
        return new ClamiConditional(SpanFrom(start), condition, whenTrue, whenFalse);
    }

    /// <summary>
    /// Parses operands and the operators between them from a level upward; all these levels group from the left.
    /// </summary>
    private ClamiExpression ParseBinary(int minimum)
    {
        int start = position;
        ClamiExpression left = ParsePrefix();
        while (ClamiExpressionModel.LevelOf(Current) is int level && level >= minimum)
        {
            int at = position;
            string op = TakeBinary(level);
            int before = writes;
            ClamiExpression right = ParseBinary(level + 1);
            if (op is "&&" or "||")
            {
                WarnAlwaysEvaluated(before, at, $"the right side of '{op}'");
            }

            left = new ClamiBinary(SpanFrom(start), op, left, right);
        }

        return left;
    }

    private ClamiExpression ParsePrefix()
    {
        int start = position;
        string op = Current;
        if (op is not ("!" or "~" or "-" or "&" or "++" or "--"))
        {
            return ParsePostfix();
        }

        if (!Enter())
        {
            return new ClamiEmptyExpression(SpanFrom(start));
        }

        if (op is "++" or "--")
        {
            model.AddIncrement(op);
            ++writes;
        }
        else
        {
            model.AddPrefix(OffsetOf(position), op);
        }

        Take(ClamiTokenRole.Operator);
        ClamiExpression operand = ParsePrefix();
        if (op == "&" && !failed && !IsVariable(operand))
        {
            Report(SlbSeverity.Error, SlbCodes.VariableExpected, start,
                "The '&' stands before something that is not a variable or an element.");
        }

        --depth;
        return new ClamiPrefix(SpanFrom(start), op, operand);
    }

    private ClamiExpression ParsePostfix()
    {
        int start = position;
        ClamiExpression operand = ParseOperand();
        bool isVariable = IsVariable(operand);
        for (int count = 1; Current is "++" or "--"; count++)
        {
            string op = Current;
            if (count > MaxNesting)
            {
                FailTooDeep();
                break;
            }

            if (!isVariable)
            {
                Report(SlbSeverity.Error, SlbCodes.VariableExpected, position,
                    $"The '{op}' stands behind something that is not a variable or an element.");
            }

            Take(ClamiTokenRole.Operator);
            ++writes;
            operand = new ClamiPostfix(SpanFrom(start), op, operand);
        }

        return operand;
    }

    private ClamiExpression ParseOperand()
    {
        int start = position;
        string value = Current;
        switch (CurrentKind)
        {
            case ClamiTokenKind.Number or ClamiTokenKind.CharacterLiteral or ClamiTokenKind.StringLiteral:
                ClamiTokenKind kind = CurrentKind.Value;
                model.AddOperand(OffsetOf(start), null);
                Take(ClamiTokenRole.Literal);
                return new ClamiLiteral(SpanFrom(start), kind, value);

            case ClamiTokenKind.Identifier:
                return ParseNamed(start, value);

            case ClamiTokenKind.Punctuation when value == "(":
                model.Open();
                Take(ClamiTokenRole.Punctuation);
                ClamiExpression inner = ParseAssignment();
                model.Close();
                Expect(")");
                return new ClamiParenthesized(SpanFrom(start), inner);

            default:
                FailExpected("a value");
                return new ClamiEmptyExpression(SpanFrom(start));
        }
    }

    private ClamiExpression ParseNamed(int start, string name)
    {
        string next = position + 1 < tokens.Count ? texts[position + 1] : "";
        if (next == "(")
        {
            Take(ClamiTokenRole.Call);
            Take(ClamiTokenRole.Punctuation);
            if (Current == ",")
            {
                // The engine makes the call at a delimiter right behind the '('.
                FailExpected("the first argument");
            }

            List<ClamiExpression> arguments = ParseList(")");
            if (arguments.Count > MaxArguments && !failed)
            {
                Report(SlbSeverity.Error, SlbCodes.LimitExceeded, start,
                    $"The call has {arguments.Count} arguments; the engine takes {MaxArguments}.");
            }

            Expect(")");
            model.AddOperand(OffsetOf(start), null);
            return new ClamiCall(SpanFrom(start), name, arguments);
        }

        Take(ClamiTokenRole.NameUse);
        model.AddOperand(OffsetOf(start), name);
        if (next != "[")
        {
            return new ClamiName(SpanFrom(start), name);
        }

        Take(ClamiTokenRole.Punctuation);
        ClamiExpression index = ParseExpression();
        Expect("]");
        return new ClamiElement(SpanFrom(start), name, index);
    }

    private string TakeBinary(int level)
    {
        string op = Current;
        model.AddBinary(OffsetOf(position), op, level);
        Take(ClamiTokenRole.Operator);
        return op;
    }

    private void WarnAlwaysEvaluated(int before, int at, string what)
    {
        // A change inside two such parts is reported for the inner one.
        if (writes > Math.Max(before, reportedWrites) && !failed)
        {
            reportedWrites = writes;
            Report(SlbSeverity.Warning, SlbCodes.AlwaysEvaluated, at,
                $"The engine always evaluates {what}, so the change of a variable there is always made.");
        }
    }

    private static bool IsVariable(ClamiExpression expression) => expression switch
    {
        ClamiName or ClamiElement => true,
        ClamiParenthesized group => IsVariable(group.Inner),
        ClamiPrefix { Operator: "++" or "--" } prefix => IsVariable(prefix.Operand),
        ClamiPostfix postfix => IsVariable(postfix.Operand),
        _ => false,
    };

    // ---- Tokens ----

    /// <summary>
    /// Counts a level of nesting; fails at <see cref="MaxNesting"/>.
    /// </summary>
    private bool Enter()
    {
        if (failed)
        {
            return false;
        }

        if (depth >= MaxNesting)
        {
            FailTooDeep();
            return false;
        }

        ++depth;
        return true;
    }

    private void Take(ClamiTokenRole role)
    {
        if (!failed && position < tokens.Count)
        {
            roles[tokens[position++]] = role;
        }
    }

    private void Expect(string token)
    {
        if (Current != token)
        {
            FailExpected($"'{token}'");
        }

        Take(ClamiTokenRole.Punctuation);
    }

    private void FailExpected(string expected) => Fail(position < tokens.Count
        ? $"'{Shorten(texts[position])}' stands where {expected} is expected."
        : $"The code ends where {expected} is expected.");

    private void FailTooDeep() =>
        Fail($"The code is nested more than {MaxNesting} levels deep here.", SlbCodes.LimitExceeded);

    private void FailNotImplemented() => Fail(
        $"The engine has no implementation of '{Current}' and ends the script.", SlbCodes.KeywordNotImplemented);

    private void Fail(string message, string issue = SlbCodes.SyntaxError)
    {
        if (failed)
        {
            return;
        }

        if (!HasLexicalError())
        {
            Report(SlbSeverity.Error, issue, position, message);
        }

        failed = true;
    }

    /// <summary>
    /// Returns whether the lexer reported an error in the current statement so far. It leaves out bytes that start no
    /// token, so another error behind one is most likely its result.
    /// </summary>
    private bool HasLexicalError()
    {
        int from = OffsetOf(statementStart);
        int to = OffsetOf(position);
        return Array.Exists(lexicalErrors, o => o >= from && o <= to);
    }

    /// <summary>
    /// Reports a problem at a token.
    /// </summary>
    private void Report(SlbSeverity severity, string issue, int token, string message) =>
        issues.Add(new ClamiIssue(severity, issue, OffsetOf(token), message));

    private int OffsetOf(int token) => token < tokens.Count ? all[tokens[token]].Start : code.Length;

    private ClamiSpan SpanFrom(int start)
    {
        int offset = OffsetOf(start);
        int end = position > start ? all[tokens[position - 1]].Start + all[tokens[position - 1]].Length : offset;
        return new ClamiSpan(text.Location(offset), offset, end - offset);
    }

    private static string Shorten(string token) => token.Length <= 40 ? token : token[..37] + "...";
}
