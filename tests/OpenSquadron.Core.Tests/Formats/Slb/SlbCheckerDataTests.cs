using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Slb;

/// <summary>
/// Data level: every SLB file and script of the player's bundles (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class SlbCheckerDataTests
{
    [Fact]
    public void Every_view_and_script_of_the_game_passes_without_a_problem()
    {
        var files = new BundleFileSet();
        files.AddGameFolder(GameData.Folder);
        var checker = new SlbChecker(files);

        List<SlbCheckResult> results =
            [.. files.List().Where(f => SlbChecker.IsCheckable(f.DisplayPath)).Select(checker.Check)];

        Assert.Contains(results, r => r.View is not null);
        Assert.Contains(results, r => r.View is null);
        Assert.All(results, r => Assert.Empty(r.Diagnostics));
        Assert.All(results.Where(r => r.View is not null), r => Assert.Equal(3, r.View!.ViewScripts.Count));
    }
}
