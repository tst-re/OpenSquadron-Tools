using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// Collects, for every variable and procedure of a set of views, the places that give it its values.
/// </summary>
internal sealed class ClamiFlowGraph
{
    private readonly ClamiSymbolIndex symbols;
    private readonly Dictionary<ClamiFlowNode, ClamiFlowSources> sources = [];
    private readonly Dictionary<(SlbLocation, string), List<ClamiFlowUse>> uses = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ClamiFlowGraph"/> class.
    /// </summary>
    /// <param name="views">The views.</param>
    /// <param name="symbols">Their symbols.</param>
    public ClamiFlowGraph(SlbViewSet views, ClamiSymbolIndex symbols)
    {
        this.symbols = symbols;
        List<ClamiFlowPlace> places =
        [
            .. views.Views.SelectMany(
                v => v.WithLayers.SelectMany(l => l.Scripts), (v, tree) => new ClamiFlowPlace(tree, v.Name)),
        ];

        // Whether a name is an array decides what the passes mean, so all declarations are read first.
        foreach (ClamiFlowPlace place in places)
        {
            Declare(place.Tree.Statements, place);
        }

        foreach (ClamiFlowPlace place in places)
        {
            Collect(place.Tree.Statements, place, null, null);
        }
    }

    /// <summary>
    /// Gets the sources of a symbol.
    /// </summary>
    public ClamiFlowSources SourcesOf(ClamiFlowNode node)
    {
        if (!sources.TryGetValue(node, out ClamiFlowSources? found))
        {
            found = new ClamiFlowSources();
            sources[node] = found;
        }

        return found;
    }

    /// <summary>
    /// Gets the symbol that the name at the start of a node stands for; null when there is none.
    /// </summary>
    public ClamiFlowNode? NodeAt(ClamiSpan span, ClamiFlowPlace place) => NodeAt(span.Start, place);

    /// <summary>
    /// Gets the names at a place of a file that stand for a symbol, one for each time the view includes the file.
    /// </summary>
    public IEnumerable<ClamiFlowUse> UsesAt(SlbLocation location, string view, ClamiSymbol symbol) =>
        uses.GetValueOrDefault((location, view), [])
            .Where(u => ReferenceEquals(NodeAt(u.Start, u.Place)?.Symbol, symbol));

    /// <summary>
    /// Gets the text of a node on one line.
    /// </summary>
    public static string TextOf(ClamiNode node, ClamiFlowPlace place) => string.Join(" ", Windows1252
        .Decode(place.Tree.Code.Span.Slice(node.Span.Start, node.Span.Length))
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private ClamiFlowNode? NodeAt(int start, ClamiFlowPlace place) =>
        symbols.At(place.Tree, start, place.View) is ClamiSymbol symbol
            ? new ClamiFlowNode(symbol, symbol.Scope == ClamiScope.Public ? "" : place.View)
            : null;

    private void AddUse(
        ClamiSpan span,
        ClamiFlowPlace place,
        ClamiCall? call = null,
        ClamiExpression? name = null,
        IReadOnlyList<ClamiExpression>? values = null)
    {
        if (!uses.TryGetValue((span.Location, place.View), out List<ClamiFlowUse>? found))
        {
            found = [];
            uses[(span.Location, place.View)] = found;
        }

        found.Add(new ClamiFlowUse(span.Start, call, name, values, place));
    }

    private void Declare(IEnumerable<ClamiNode> nodes, ClamiFlowPlace place)
    {
        foreach (ClamiNode node in nodes)
        {
            if (node is ClamiVariable { Size: not null } variable &&
                NodeAt(variable.NameSpan, place) is ClamiFlowNode array)
            {
                SourcesOf(array).IsArray = true;
            }
            else if (node is ClamiProcedure procedure &&
                NodeAt(procedure.NameSpan, place) is ClamiFlowNode called)
            {
                var parameters = new List<ClamiFlowNode>();
                foreach (ClamiParameter parameter in procedure.Parameters)
                {
                    if (NodeAt(parameter.NameSpan, place) is ClamiFlowNode named)
                    {
                        SourcesOf(named).Parameter = (called, parameters.Count);
                        parameters.Add(named);
                    }
                }

                SourcesOf(called).Definitions.Add([.. parameters]);
            }

            Declare(ClamiNodes.ChildrenOf(node), place);
        }
    }

    private void Collect(
        IEnumerable<ClamiNode> nodes, ClamiFlowPlace place, ClamiFlowNode? procedure, ClamiCall? around)
    {
        foreach (ClamiNode node in nodes)
        {
            ClamiFlowNode? inside = procedure;
            ClamiCall? call = around;
            if (node is ClamiName or ClamiElement)
            {
                AddUse(node.Span, place, name: (ClamiExpression)node);
            }

            switch (node)
            {
                case ClamiProcedure n:
                    inside = NodeAt(n.NameSpan, place);
                    call = null;
                    CollectEnd(n, inside, place);
                    break;
                case ClamiReturn n when procedure is ClamiFlowNode returning:
                    AddResult(returning, n.Value, place);
                    break;
                case ClamiVariable n:
                    AddUse(n.NameSpan, place, values: n.Initializers);
                    if (NodeAt(n.NameSpan, place) is ClamiFlowNode declared)
                    {
                        foreach (ClamiExpression value in n.Initializers)
                        {
                            SourcesOf(declared).Values.Add((value, place));
                            PassRoots(value, new ClamiFlowPass(null, 0, declared, place));
                        }
                    }

                    break;
                case ClamiAssignment n:
                    CollectAssignment(n, place);
                    break;
                case ClamiPrefix { Operator: "++" or "--" } n:
                    CollectStep(n, n.Operand, place);
                    break;
                case ClamiPostfix n:
                    CollectStep(n, n.Operand, place);
                    break;
                case ClamiCall n:
                    call = n;
                    AddUse(n.Span, place, call: n);
                    if (NodeAt(n.Span, place) is ClamiFlowNode called)
                    {
                        SourcesOf(called).Calls.Add((n, place));
                    }

                    for (int i = 0; i < n.Arguments.Count; i++)
                    {
                        PassRoots(n.Arguments[i], new ClamiFlowPass(n, i, null, place));
                    }

                    break;
                case ClamiName n when around is not null &&
                    NodeAt(n.Span, place)?.Symbol.Kind == ClamiSymbolKind.Constant:
                    AddUse(n.Span, place, call: around);
                    break;
            }

            Collect(ClamiNodes.ChildrenOf(node), place, inside, call);
        }
    }

    private void CollectAssignment(ClamiAssignment assignment, ClamiFlowPlace place)
    {
        if (VariableOf(assignment.Target) is not ClamiExpression target)
        {
            return;
        }

        AddUse(target.Span, place, values: [assignment.Value]);
        if (NodeAt(target.Span, place) is ClamiFlowNode node)
        {
            ValuesOf(target, node).Add((assignment.Value, place));
            bool isMemory = IsMemory(target, node);
            PassRoots(assignment.Value, new ClamiFlowPass(null, 0, isMemory ? null : node, place, assignment));
        }
    }

    /// <summary>
    /// Records a <c>++</c> or <c>--</c>: the value is computed with the number 1.
    /// </summary>
    private void CollectStep(ClamiExpression step, ClamiExpression operand, ClamiFlowPlace place)
    {
        if (VariableOf(operand) is ClamiExpression target &&
            NodeAt(target.Span, place) is ClamiFlowNode node)
        {
            ClamiFlowSources found = SourcesOf(node);
            (IsMemory(target, node) ? found.ElementDirect : found.Direct).Add(
                new ClamiOriginSource(ClamiOriginKind.Number, step.Span.Location, TextOf(step, place)));
        }
    }

    private List<(ClamiExpression Value, ClamiFlowPlace Place)> ValuesOf(ClamiExpression target, ClamiFlowNode node) =>
        IsMemory(target, node) ? SourcesOf(node).ElementValues : SourcesOf(node).Values;

    /// <summary>
    /// Returns whether a target is in the memory that a variable points to, not in the variable.
    /// </summary>
    private bool IsMemory(ClamiExpression target, ClamiFlowNode node) =>
        target is ClamiElement && !SourcesOf(node).IsArray;

    /// <summary>
    /// Records the result of a procedure that can end without <c>return</c>: the game gives the value of the last
    /// expression, which is followed when it is the last statement.
    /// </summary>
    private void CollectEnd(ClamiProcedure procedure, ClamiFlowNode? node, ClamiFlowPlace place)
    {
        if (node is not ClamiFlowNode called || AlwaysReturns(procedure.Body))
        {
            return;
        }

        if (procedure.Body.Statements.LastOrDefault(s => s is not ClamiEmptyStatement) is
            ClamiExpressionStatement { EndsWithComma: false } last)
        {
            AddResult(called, last.Expression, place);
        }
        else
        {
            SourcesOf(called).Direct.Add(new ClamiOriginSource(
                ClamiOriginKind.Unknown, procedure.NameSpan.Location, $"{procedure.Name} without return"));
        }
    }

    private void AddResult(ClamiFlowNode procedure, ClamiExpression value, ClamiFlowPlace place)
    {
        SourcesOf(procedure).Values.Add((value, place));
        PassRoots(value, new ClamiFlowPass(null, 0, procedure, place));
    }

    private static bool AlwaysReturns(ClamiStatement statement) => statement switch
    {
        ClamiReturn => true,
        ClamiBlock n => n.Statements.Any(AlwaysReturns),
        ClamiIf { Else: not null } n => AlwaysReturns(n.Then) && AlwaysReturns(n.Else),
        _ => false,
    };

    /// <summary>
    /// Records where the addresses go that an expression gives.
    /// </summary>
    private void PassRoots(ClamiExpression expression, ClamiFlowPass pass)
    {
        switch (expression)
        {
            case ClamiName:
                if (NodeAt(expression.Span, pass.Place) is ClamiFlowNode node)
                {
                    (SourcesOf(node).IsArray ? SourcesOf(node).AddressPasses : SourcesOf(node).ValuePasses).Add(pass);
                }

                break;
            case ClamiElement or ClamiCall:
                // An address kept in an array, or returned by a procedure.
                if (NodeAt(expression.Span, pass.Place) is ClamiFlowNode holder)
                {
                    SourcesOf(holder).ValuePasses.Add(pass);
                }

                if (expression is ClamiCall { Arguments.Count: > 0 } call &&
                    ClamiBuiltinSources.ReturnsFirstArgument(call.Name))
                {
                    PassRoots(call.Arguments[0], pass);
                }

                break;
            case ClamiPrefix { Operator: "&" } prefix:
                if (VariableOf(prefix.Operand) is ClamiExpression target &&
                    NodeAt(target.Span, pass.Place) is ClamiFlowNode named)
                {
                    (IsMemory(target, named) ? SourcesOf(named).ValuePasses : SourcesOf(named).AddressPasses).Add(pass);
                }

                break;
            case ClamiConditional conditional:
                PassRoots(conditional.WhenTrue, pass);
                PassRoots(conditional.WhenFalse, pass);
                break;
            case ClamiAssignment assignment:
                PassRoots(assignment.Value, pass);
                if (assignment.Operator != "=")
                {
                    PassRoots(assignment.Target, pass);
                }

                break;
            case ClamiPostfix postfix:
                PassRoots(postfix.Operand, pass);
                break;
            case ClamiPrefix { Operator: "++" or "--" } step:
                PassRoots(step.Operand, pass);
                break;
            case ClamiParenthesized or ClamiBinary { Operator: "+" or "-" }:
                foreach (ClamiExpression part in ClamiNodes.ChildrenOf(expression).OfType<ClamiExpression>())
                {
                    PassRoots(part, pass);
                }

                break;
        }
    }

    /// <summary>
    /// Gets the variable or element that an expression in parentheses is; null for any other expression.
    /// </summary>
    private static ClamiExpression? VariableOf(ClamiExpression expression)
    {
        while (expression is ClamiParenthesized parenthesized)
        {
            expression = parenthesized.Inner;
        }

        return expression is ClamiName or ClamiElement ? expression : null;
    }
}
