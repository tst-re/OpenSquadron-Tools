using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami.Symbols;

/// <summary>
/// Data level: the names in every script of the views the game uses (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class ClamiSymbolIndexDataTests
{
    private static SlbViewSet Views()
    {
        var files = new BundleFileSet();
        files.AddGameFolder(GameData.Folder);
        return SlbViewSet.Load(files, SlbViewSet.StartViews);
    }

    [Fact]
    public void The_game_uses_ten_views_and_one_layer()
    {
        SlbViewSet set = Views();

        Assert.Equal(10, set.Views.Count);
        Assert.Single(
            set.Views.SelectMany(v => v.Layers).Select(v => v.Name).Distinct(StringComparer.OrdinalIgnoreCase));
        Assert.Single(set.Missing);
        Assert.Single(set.Unresolved);
    }

    [Fact]
    public void Every_name_in_every_view_has_exactly_one_meaning()
    {
        SlbViewSet set = Views();
        ClamiSymbolIndex index = ClamiSymbolIndex.Build(set);
        IEnumerable<(string View, SlbLocation Location, string Name)> names = set.Views
            .SelectMany(v => v.WithLayers.SelectMany(l => l.Scripts).SelectMany(t => t.Tokens
                .Where(token => token.Role is ClamiTokenRole.NameUse or ClamiTokenRole.Call
                    or ClamiTokenRole.VariableDeclaration or ClamiTokenRole.ParameterDeclaration
                    or ClamiTokenRole.ProcedureDeclaration)
                .Select(token => (v.Name, token.Location, t.TextOf(token)))))
            .Distinct();
        IEnumerable<(string View, SlbLocation Location, string Name)> found = index.Symbols
            .Where(s => s.Kind is not (ClamiSymbolKind.ViewObject or ClamiSymbolKind.View))
            .SelectMany(s => s.Usages.SelectMany(u => u.Views.Select(v => (v, u.Location, s.Name))));

        Assert.Equal(
            names.OrderBy(n => n.ToString(), StringComparer.Ordinal),
            found.OrderBy(n => n.ToString(), StringComparer.Ordinal));
    }

    [Fact]
    public void Six_names_are_declared_nowhere()
    {
        // Procedures that a shared script calls and only some views define, one that a view calls without defining it,
        // and a line that the count of a CODE block takes into the script.
        Assert.Equal(6, ClamiSymbolIndex.Build(Views()).Symbols.Count(s => s.Kind == ClamiSymbolKind.Unknown));
    }
}
