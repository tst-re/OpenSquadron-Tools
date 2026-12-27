using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// Finds where the values in the scripts of a set of views can come from.
/// </summary>
/// <remarks>
/// A value is followed backwards through assignments, <c>&amp;name</c> arguments, the callers of a procedure and the
/// results of procedures, in the views of the usage; a <c>public</c> name through all views. The order in which
/// statements run and their conditions are not followed, so the result is what a value may come from.
/// </remarks>
public sealed class ClamiOriginIndex
{
    private readonly ClamiFlowGraph graph;

    private ClamiOriginIndex(ClamiFlowGraph graph) => this.graph = graph;

    /// <summary>
    /// Reads the scripts of the views.
    /// </summary>
    /// <param name="views">The views.</param>
    /// <param name="symbols">The symbols of the same views.</param>
    /// <returns>The index.</returns>
    public static ClamiOriginIndex Build(SlbViewSet views, ClamiSymbolIndex symbols) =>
        new(new ClamiFlowGraph(views, symbols));

    /// <summary>
    /// Finds the sources of the values at a usage: the arguments of a call, also for a builtin constant that is an
    /// argument of it; the values a write or declaration gives; or the value that is read.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="usage">One of its usages.</param>
    /// <returns>The values; none for a usage without a value, such as the declaration of a procedure.</returns>
    public IReadOnlyList<ClamiValueOrigins> Of(ClamiSymbol symbol, ClamiUsage usage)
    {
        if (usage.Kind is ClamiUsageKind.Text or ClamiUsageKind.Reference ||
            symbol.Kind is ClamiSymbolKind.ViewObject or ClamiSymbolKind.View)
        {
            return [];
        }

        var values = new SortedDictionary<int, (string Parameter, List<IReadOnlySet<ClamiOriginSource>> Views)>();
        foreach (string view in usage.Views)
        {
            foreach ((int argument, string parameter, IReadOnlySet<ClamiOriginSource> origins)
                in ValuesOf(symbol, usage, view))
            {
                if (!values.TryGetValue(
                    argument, out (string Parameter, List<IReadOnlySet<ClamiOriginSource>> Views) value))
                {
                    value = (parameter, []);
                    values[argument] = value;
                }

                value.Views.Add(origins);
            }
        }

        return [.. values.Select(v => new ClamiValueOrigins(v.Key, v.Value.Parameter, [.. Join(v.Value.Views)
            .OrderBy(o => o.Kind)
            .ThenBy(o => o.Location.Path, StringComparer.Ordinal)
            .ThenBy(o => o.Location.Line)
            .ThenBy(o => o.Location.Column)]))];
    }

    /// <summary>
    /// Joins the sources of a value in several views. A view that includes a procedure without calling it adds nothing
    /// to the views that call it.
    /// </summary>
    private static IEnumerable<ClamiOriginSource> Join(List<IReadOnlySet<ClamiOriginSource>> views) =>
        views.SelectMany(v => v).Distinct()
            .Where(o => o.Kind != ClamiOriginKind.NotCalled || views.All(v => v.Contains(o)));

    private IEnumerable<(int Argument, string Parameter, IReadOnlySet<ClamiOriginSource> Origins)> ValuesOf(
        ClamiSymbol symbol, ClamiUsage usage, string view)
    {
        foreach (ClamiFlowUse use in graph.UsesAt(usage.Location, view, symbol))
        {
            if (use.Call is ClamiCall call)
            {
                ClamiFlowNode[] parameters = graph.NodeAt(call.Span, use.Place) is ClamiFlowNode called
                    ? graph.SourcesOf(called).Definitions.LastOrDefault() ?? []
                    : [];
                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    yield return (
                        i + 1,
                        i < parameters.Length ? parameters[i].Symbol.Name : "",
                        new ClamiOriginSearch(graph).Of(call.Arguments[i], use.Place));
                }
            }
            else if (use.Values is { Count: > 0 } values && usage.Kind != ClamiUsageKind.ReadWrite)
            {
                yield return (0, "", values.SelectMany(v => new ClamiOriginSearch(graph).Of(v, use.Place)).ToHashSet());
            }
            else if (use.Name is not null && usage.Kind != ClamiUsageKind.Write &&
                symbol.Kind is ClamiSymbolKind.Variable or ClamiSymbolKind.Parameter)
            {
                yield return (0, "", new ClamiOriginSearch(graph).Of(use.Name, use.Place));
            }
        }

        if (symbol.Kind == ClamiSymbolKind.Parameter && usage.Kind == ClamiUsageKind.Declaration)
        {
            yield return (0, "", new ClamiOriginSearch(graph).Of(new ClamiFlowNode(symbol, view)));
        }
    }
}
