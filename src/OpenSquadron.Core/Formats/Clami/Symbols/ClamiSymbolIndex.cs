using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// The names in the scripts of a set of views: what each stands for and every place that uses it.
/// </summary>
/// <remarks>
/// The game compiles an included file and the scripts of a layer once for each view. Names of several views with a
/// declaration at the same place are one symbol here.
/// </remarks>
public sealed class ClamiSymbolIndex
{
    private readonly Dictionary<(ClamiSyntaxTree, int, string), ClamiSymbol> names;

    private ClamiSymbolIndex(
        IReadOnlyList<ClamiSymbol> symbols, Dictionary<(ClamiSyntaxTree, int, string), ClamiSymbol> names)
    {
        Symbols = symbols;
        this.names = names;
    }

    /// <summary>
    /// Gets the symbols, by name and then by their first place.
    /// </summary>
    public IReadOnlyList<ClamiSymbol> Symbols { get; }

    /// <summary>
    /// Finds the symbols of a set of views.
    /// </summary>
    /// <param name="set">The views.</param>
    /// <returns>The index.</returns>
    public static ClamiSymbolIndex Build(SlbViewSet set)
    {
        var publicNames = new ClamiNameTable();
        var viewFiles = new Dictionary<string, ClamiSymbolDraft>(StringComparer.Ordinal);
        foreach (SlbReference view in set.Views.SelectMany(v => v.WithLayers).Select(v => v.Reference)
            .Concat(set.Missing))
        {
            viewFiles.TryAdd(
                BundleFileSet.ToEntryName(view.Path),
                new ClamiSymbolDraft(ClamiSymbolKind.View, ClamiScope.None, set.NameOf(view)));
        }

        foreach (SlbGameView view in set.Views)
        {
            ClamiBinder.CollectPublic(view, publicNames);
        }

        List<ClamiSymbolDraft> drafts =
            [.. set.Views.SelectMany(v => ClamiBinder.Bind(v, publicNames, viewFiles))];
        drafts.AddRange(publicNames.Variables.Values);
        drafts.AddRange(publicNames.Procedures.Values);
        drafts.AddRange(viewFiles.Values);
        List<string> order = [.. set.Views.Select(v => v.Name)];
        var symbols = new List<ClamiSymbol>();
        var names = new Dictionary<(ClamiSyntaxTree, int, string), ClamiSymbol>();
        foreach (List<ClamiSymbolDraft> group in Join(drafts).Where(g => g.Any(d => d.Usages.Count > 0)))
        {
            ClamiSymbol symbol = ToSymbol(group, order);
            symbols.Add(symbol);
            foreach ((ClamiSyntaxTree, int, string) name in group.SelectMany(d => d.Names))
            {
                names[name] = symbol;
            }
        }

        return new ClamiSymbolIndex(
            [
                .. symbols
                    .OrderBy(s => s.Name, StringComparer.Ordinal)
                    .ThenBy(s => s.Kind)
                    .ThenBy(s => s.Usages[0].Location.Path, StringComparer.Ordinal)
                    .ThenBy(s => s.Usages[0].Location.Line)
                    .ThenBy(s => s.Usages[0].Location.Column),
            ],
            names);
    }

    /// <summary>
    /// Gets the symbol that a name in a script stands for. A file that a view includes twice can give one place in the
    /// file two meanings, so the place alone is not enough.
    /// </summary>
    /// <param name="tree">The script.</param>
    /// <param name="start">The offset of the name in the code of the script.</param>
    /// <param name="view">The name of the view.</param>
    /// <returns>The symbol; null when there is no name at the offset.</returns>
    internal ClamiSymbol? At(ClamiSyntaxTree tree, int start, string view) =>
        names.GetValueOrDefault((tree, start, view));

    /// <summary>
    /// Finds the symbols with a name.
    /// </summary>
    /// <param name="name">The name; upper and lower case differ, except in the file name of a view.</param>
    /// <returns>The symbols, none when no script uses the name.</returns>
    public IEnumerable<ClamiSymbol> Find(string name) => Symbols.Where(s => s.Kind == ClamiSymbolKind.View
        ? s.Name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
            SlbGameView.FileNameOf(s.Name).Equals(name, StringComparison.OrdinalIgnoreCase)
        : s.Name.Equals(name, StringComparison.Ordinal));

    /// <summary>
    /// Groups the drafts that are one symbol: those of one scope with a declaration at the same place, and names
    /// without a declaration by kind. An included file can declare a variable of the view in one script and a local
    /// one in another.
    /// </summary>
    private static IEnumerable<List<ClamiSymbolDraft>> Join(List<ClamiSymbolDraft> drafts)
    {
        var groups = new Dictionary<ClamiSymbolDraft, List<ClamiSymbolDraft>>();
        var byPlace =
            new Dictionary<(bool IsProcedure, ClamiScope Scope, string Name, object Place), ClamiSymbolDraft>();
        foreach (ClamiSymbolDraft draft in drafts)
        {
            groups[draft] = [draft];
            List<object> places = draft.Kind is ClamiSymbolKind.Function or ClamiSymbolKind.Constant
                or ClamiSymbolKind.Unknown or ClamiSymbolKind.View
                    ? [draft.Kind]
                    : [.. draft.Usages.Where(u => u.Kind == ClamiUsageKind.Declaration)
                        .Select(u => (object)(draft.Kind == ClamiSymbolKind.ViewObject, u.Location))];
            foreach (object place in places)
            {
                (bool, ClamiScope, string, object) key =
                    (draft.Kind == ClamiSymbolKind.Procedure, draft.Scope, draft.Name, place);
                if (byPlace.TryAdd(key, draft))
                {
                    continue;
                }

                List<ClamiSymbolDraft> into = groups[byPlace[key]];
                List<ClamiSymbolDraft> from = groups[draft];
                if (into != from)
                {
                    into.AddRange(from);
                    from.ForEach(d => groups[d] = into);
                }
            }
        }

        return groups.Values.Distinct();
    }

    private static ClamiSymbol ToSymbol(List<ClamiSymbolDraft> drafts, List<string> order)
    {
        IEnumerable<ClamiUsage> usages = drafts.SelectMany(d => d.Usages)
            .GroupBy(u => (u.Kind, u.Location))
            .Select(g => new ClamiUsage(
                g.Key.Kind,
                g.Key.Location,
                g.First().Text,
                [.. g.Select(u => u.View).Distinct(StringComparer.Ordinal).OrderBy(order.IndexOf)]))
            .OrderBy(u => u.Location.Path, StringComparer.Ordinal)
            .ThenBy(u => u.Location.Line)
            .ThenBy(u => u.Location.Column);
        return new ClamiSymbol(drafts[0].Kind, drafts[0].Scope, drafts[0].Name, [.. usages]);
    }
}
