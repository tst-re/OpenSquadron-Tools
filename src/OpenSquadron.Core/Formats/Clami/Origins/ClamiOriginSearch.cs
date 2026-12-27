using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// Follows one value backwards to its sources. Every symbol is visited once, so the search ends also for values that
/// depend on themselves.
/// </summary>
internal sealed class ClamiOriginSearch(ClamiFlowGraph graph)
{
    private readonly HashSet<ClamiOriginSource> origins = [];
    private readonly HashSet<(ClamiFlowNode, ClamiFlowMode)> seen = [];
    private readonly Stack<(ClamiFlowNode Node, ClamiFlowMode Mode)> waiting = new();

    /// <summary>
    /// Gets the sources of an expression.
    /// </summary>
    public IReadOnlySet<ClamiOriginSource> Of(ClamiExpression expression, ClamiFlowPlace place)
    {
        Follow(expression, place, ClamiFlowMode.Value);
        if (Run().Count == 0)
        {
            origins.Add(new ClamiOriginSource(
                ClamiOriginKind.Unknown, expression.Span.Location, ClamiFlowGraph.TextOf(expression, place)));
        }

        return origins;
    }

    /// <summary>
    /// Gets the sources of the value of a variable.
    /// </summary>
    public IReadOnlySet<ClamiOriginSource> Of(ClamiFlowNode node)
    {
        Visit(node, ClamiFlowMode.Value);
        if (Run().Count == 0)
        {
            Add(ClamiOriginKind.Unknown, node);
        }

        return origins;
    }

    private HashSet<ClamiOriginSource> Run()
    {
        while (waiting.TryPop(out (ClamiFlowNode Node, ClamiFlowMode Mode) next))
        {
            switch (next.Node.Symbol.Kind)
            {
                case ClamiSymbolKind.Procedure when next.Mode == ClamiFlowMode.Written:
                    FollowPasses(graph.SourcesOf(next.Node).ValuePasses);
                    break;
                case ClamiSymbolKind.Procedure:
                    FollowAll(graph.SourcesOf(next.Node).Values, next.Mode);
                    origins.UnionWith(graph.SourcesOf(next.Node).Direct);
                    break;
                case ClamiSymbolKind.Variable or ClamiSymbolKind.Parameter:
                    FollowVariable(next.Node, next.Mode);
                    break;
                default:
                    Add(ClamiOriginKind.Unknown, next.Node);
                    break;
            }
        }

        return origins;
    }

    private void Visit(ClamiFlowNode node, ClamiFlowMode mode)
    {
        if (seen.Add((node, mode)))
        {
            waiting.Push((node, mode));
        }
    }

    private void FollowVariable(ClamiFlowNode node, ClamiFlowMode mode)
    {
        ClamiFlowSources sources = graph.SourcesOf(node);
        if (mode == ClamiFlowMode.Written)
        {
            FollowAll(sources.ElementValues, ClamiFlowMode.Value);
            origins.UnionWith(sources.ElementDirect);
            FollowPasses(sources.ValuePasses);

            // An array of addresses that is handed on as a whole.
            FollowPasses(sources.AddressPasses, onlyProcedures: true);
            return;
        }

        FollowAll(sources.Values, mode);
        if (mode == ClamiFlowMode.Value)
        {
            origins.UnionWith(sources.Direct);
        }

        int callers = 0;
        if (sources.Parameter is (ClamiFlowNode procedure, int index))
        {
            foreach ((ClamiCall call, ClamiFlowPlace place) in graph.SourcesOf(procedure).Calls)
            {
                ++callers;
                if (index < call.Arguments.Count)
                {
                    Follow(call.Arguments[index], place, mode);
                }
                else
                {
                    origins.Add(new ClamiOriginSource(
                        ClamiOriginKind.Unknown, call.Span.Location, ClamiFlowGraph.TextOf(call, place)));
                }
            }
        }

        if (mode == ClamiFlowMode.Pointee)
        {
            Visit(node, ClamiFlowMode.Written);
        }

        FollowPasses(sources.AddressPasses);
        if (sources.Values.Count + sources.Direct.Count + callers == 0 && !IsWritten(node, mode))
        {
            Add(sources.Parameter is null ? ClamiOriginKind.NotSet : ClamiOriginKind.NotCalled, node);
        }
    }

    private void FollowAll(List<(ClamiExpression Value, ClamiFlowPlace Place)> values, ClamiFlowMode mode)
    {
        foreach ((ClamiExpression value, ClamiFlowPlace place) in values)
        {
            Follow(value, place, mode);
        }
    }

    /// <summary>
    /// Follows what is written through an address that is handed on.
    /// </summary>
    private void FollowPasses(List<ClamiFlowPass> passes, bool onlyProcedures = false)
    {
        foreach (ClamiFlowPass pass in passes)
        {
            if (pass.Target is ClamiFlowNode target)
            {
                Visit(target, ClamiFlowMode.Written);
            }
            else if (pass.Store is ClamiAssignment store)
            {
                // The address is in memory that is reached by another way; what is written there is not known.
                origins.Add(new ClamiOriginSource(
                    ClamiOriginKind.Unknown, store.Span.Location, ClamiFlowGraph.TextOf(store, pass.Place)));
            }
            else if (pass.Call is ClamiCall call &&
                graph.NodeAt(call.Span, pass.Place) is ClamiFlowNode called)
            {
                if (called.Symbol.Kind == ClamiSymbolKind.Function && !onlyProcedures)
                {
                    FollowBuiltin(call, pass);
                }

                foreach (ClamiFlowNode parameter in ParametersOf(called, pass.Argument))
                {
                    Visit(parameter, ClamiFlowMode.Written);
                }
            }
        }
    }

    private void FollowBuiltin(ClamiCall call, ClamiFlowPass pass)
    {
        switch (ClamiBuiltinSources.EffectOf(call.Name, pass.Argument))
        {
            case ClamiBuiltinEffect.Writes:
                AddCall(call, pass.Place, writes: true);
                break;
            case ClamiBuiltinEffect.Copies when call.Arguments.Count > 1:
                Follow(call.Arguments[1], pass.Place, ClamiFlowMode.Pointee);
                break;
        }
    }

    private IEnumerable<ClamiFlowNode> ParametersOf(ClamiFlowNode procedure, int argument) =>
        graph.SourcesOf(procedure).Definitions.Where(d => argument < d.Length).Select(d => d[argument]);

    /// <summary>
    /// Returns whether a call or a procedure can write the variable, or for <see cref="ClamiFlowMode.Pointee"/> the
    /// memory it points to.
    /// </summary>
    private bool IsWritten(ClamiFlowNode node, ClamiFlowMode mode)
    {
        ClamiFlowSources start = graph.SourcesOf(node);
        var passes = new Stack<ClamiFlowPass>(start.AddressPasses);
        var visited = new HashSet<ClamiFlowNode>();
        if (mode == ClamiFlowMode.Pointee)
        {
            visited.Add(node);
            start.ValuePasses.ForEach(passes.Push);
            if (start.ElementValues.Count + start.ElementDirect.Count > 0)
            {
                return true;
            }
        }

        while (passes.TryPop(out ClamiFlowPass? pass))
        {
            ClamiFlowNode? called = pass.Call is null ? null : graph.NodeAt(pass.Call.Span, pass.Place);
            if ((pass.Call is null && pass.Target is null) ||
                (called?.Symbol.Kind == ClamiSymbolKind.Function &&
                    ClamiBuiltinSources.EffectOf(pass.Call!.Name, pass.Argument) != ClamiBuiltinEffect.None))
            {
                return true;
            }

            IEnumerable<ClamiFlowNode> next = pass.Target is ClamiFlowNode target
                ? [target]
                : called is ClamiFlowNode procedure ? ParametersOf(procedure, pass.Argument) : [];
            foreach (ClamiFlowNode reached in next.Where(visited.Add))
            {
                ClamiFlowSources sources = graph.SourcesOf(reached);
                if (sources.ElementValues.Count + sources.ElementDirect.Count > 0)
                {
                    return true;
                }

                sources.ValuePasses.ForEach(passes.Push);
            }
        }

        return false;
    }

    private void Follow(ClamiExpression expression, ClamiFlowPlace place, ClamiFlowMode mode)
    {
        switch (expression)
        {
            case ClamiLiteral literal:
                FollowLiteral(literal, literal, place, mode);
                break;
            case ClamiPrefix { Operator: "-", Operand: ClamiLiteral { Kind: not ClamiTokenKind.StringLiteral } number }:
                FollowLiteral(expression, number, place, mode);
                break;
            case ClamiEmptyExpression:
                // The game takes an empty expression as 1.
                if (mode == ClamiFlowMode.Value)
                {
                    origins.Add(new ClamiOriginSource(ClamiOriginKind.Number, expression.Span.Location, "1"));
                }

                break;
            case ClamiName or ClamiElement:
                FollowName(expression, place, mode);
                break;
            case ClamiPrefix { Operator: "&" } prefix when mode == ClamiFlowMode.Pointee:
                Follow(prefix.Operand, place, ClamiFlowMode.Value);
                break;
            case ClamiPrefix { Operator: "&" }:
                origins.Add(new ClamiOriginSource(
                    ClamiOriginKind.Address, expression.Span.Location, ClamiFlowGraph.TextOf(expression, place)));
                break;
            case ClamiCall call:
                if (graph.NodeAt(call.Span, place) is ClamiFlowNode called &&
                    called.Symbol.Kind == ClamiSymbolKind.Procedure)
                {
                    Visit(called, mode);
                }
                else if (call.Arguments.Count > 0 && ClamiBuiltinSources.ReturnsFirstArgument(call.Name))
                {
                    Follow(call.Arguments[0], place, mode);
                }
                else
                {
                    AddCall(call, place, writes: false);
                }

                break;
            case ClamiConditional conditional:
                Follow(conditional.WhenTrue, place, mode);
                Follow(conditional.WhenFalse, place, mode);
                break;
            case ClamiAssignment { Operator: "=" } assignment:
                Follow(assignment.Value, place, mode);
                break;
            default:
                foreach (ClamiExpression part in ClamiNodes.ChildrenOf(expression).OfType<ClamiExpression>())
                {
                    Follow(part, place, mode);
                }

                break;
        }
    }

    private void FollowLiteral(ClamiExpression whole, ClamiLiteral literal, ClamiFlowPlace place, ClamiFlowMode mode)
    {
        bool isText = literal.Kind == ClamiTokenKind.StringLiteral;
        if (isText || mode != ClamiFlowMode.Pointee)
        {
            origins.Add(new ClamiOriginSource(
                isText ? ClamiOriginKind.Text : ClamiOriginKind.Number,
                whole.Span.Location,
                ClamiFlowGraph.TextOf(whole, place)));
        }
    }

    private void FollowName(ClamiExpression expression, ClamiFlowPlace place, ClamiFlowMode mode)
    {
        if (graph.NodeAt(expression.Span, place) is not ClamiFlowNode node)
        {
            origins.Add(new ClamiOriginSource(
                ClamiOriginKind.Unknown, expression.Span.Location, ClamiFlowGraph.TextOf(expression, place)));
            return;
        }

        switch (node.Symbol.Kind)
        {
            case ClamiSymbolKind.Constant when mode == ClamiFlowMode.Pointee && node.Symbol.Name == "NULL":
                break;
            case ClamiSymbolKind.Constant or ClamiSymbolKind.Procedure or ClamiSymbolKind.Unknown:
                origins.Add(new ClamiOriginSource(
                    node.Symbol.Kind switch
                    {
                        ClamiSymbolKind.Constant => ClamiOriginKind.Constant,
                        ClamiSymbolKind.Procedure => ClamiOriginKind.Address,
                        _ => ClamiOriginKind.Unknown,
                    },
                    expression.Span.Location,
                    node.Symbol.Name));
                break;
            default:
                // The name of an array is the address of its elements; their values are what is of interest.
                bool isArray = graph.SourcesOf(node).IsArray;
                bool isElement = expression is ClamiElement;
                bool isMemory = mode == ClamiFlowMode.Pointee ? isElement || !isArray : isElement && !isArray;
                Visit(node, isMemory ? ClamiFlowMode.Pointee : ClamiFlowMode.Value);
                break;
        }
    }

    private void AddCall(ClamiCall call, ClamiFlowPlace place, bool writes)
    {
        ClamiFlowNode? called = graph.NodeAt(call.Span, place);
        ClamiOriginKind kind = called?.Symbol.Kind == ClamiSymbolKind.Function
            ? ClamiBuiltinSources.KindOf(call.Name, (call.Arguments.ElementAtOrDefault(1) as ClamiName)?.Name, writes)
            : ClamiOriginKind.Unknown;
        origins.Add(new ClamiOriginSource(kind, call.Span.Location, ClamiFlowGraph.TextOf(call, place)));
    }

    private void Add(ClamiOriginKind kind, ClamiFlowNode node) =>
        origins.Add(new ClamiOriginSource(kind, node.Symbol.Usages[0].Location, node.Symbol.Name));
}
