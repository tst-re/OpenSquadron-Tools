using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Origins;
using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami.Origins;

/// <summary>
/// Data level: the values of the scripts of the views the game uses (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class ClamiOriginIndexDataTests
{
    [Fact]
    public void Calls_that_set_a_position_use_numbers_or_the_bounds_of_objects()
    {
        var files = new BundleFileSet();
        files.AddGameFolder(GameData.Folder);
        SlbViewSet views = SlbViewSet.Load(files, SlbViewSet.StartViews);
        ClamiSymbolIndex symbols = ClamiSymbolIndex.Build(views);
        ClamiOriginIndex origins = ClamiOriginIndex.Build(views, symbols);
        (string Name, int First, int Last)[] setters =
        [
            ("OBJECT_SETVAL_bounds", 3, 6), ("OBJECT_SETVAL_slide", 3, 4), ("GRAPHIC_SETVAL_source_cr", 3, 6),
            ("gra_RefreshRect", 1, 4), ("ctl_MouseSetXY", 1, 2),
        ];

        List<HashSet<ClamiOriginKind>> calls =
        [
            .. setters.SelectMany(p => symbols.Find(p.Name).SelectMany(s => s.Usages.Select(u =>
                origins.Of(s, u).Where(v => v.Argument >= p.First && v.Argument <= p.Last)
                    .SelectMany(v => v.Origins).Select(o => o.Kind).ToHashSet()))),
        ];

        Assert.NotEmpty(calls);
        Assert.All(calls, c => Assert.True(
            c.Contains(ClamiOriginKind.Number) || c.Contains(ClamiOriginKind.ObjectBounds)));
        Assert.All(calls, c => Assert.DoesNotContain(ClamiOriginKind.Unknown, c));
        Assert.All(calls, c => Assert.DoesNotContain(ClamiOriginKind.NotSet, c));
    }
}
