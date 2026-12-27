using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Slb;

/// <summary>
/// Data level: every SLB file and script of the player's bundles (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class SlbCheckerDataTests
{
    [Fact]
    public void Every_view_and_script_of_the_game_passes_without_an_error()
    {
        var files = new BundleFileSet();
        files.AddGameFolder(GameData.Folder);
        var checker = new SlbChecker(files);

        List<SlbCheckResult> results =
            [.. files.List().Where(f => SlbChecker.IsCheckable(f.DisplayPath)).Select(checker.Check)];

        Assert.Contains(results, r => r.View is not null);
        Assert.Contains(results, r => r.View is null);
        Assert.All(results, r => Assert.Equal(0, r.ErrorCount));

        // One object script of the video settings has no ';' at its end, in both copies of the view.
        Assert.Equal(
            [("VIDEO.SLB", SlbCodes.LastSemicolonMissing), ("VIDEO_P.SLB", SlbCodes.LastSemicolonMissing)],
            results.SelectMany(r => r.Diagnostics)
                .Select(d => (Name: d.Location.Path[(d.Location.Path.LastIndexOf('/') + 1)..], d.Code))
                .OrderBy(d => d.Name, StringComparer.Ordinal));
        IEnumerable<ClamiSyntaxTree?> trees = results.SelectMany(r => r.View is SlbFile view
            ? view.ViewScripts.Concat(view.Objects.Select(o => o.Script)).Select(b => b.Syntax)
            : [r.Script]);
        Assert.All(trees.OfType<ClamiSyntaxTree>(), t => Assert.DoesNotContain(
            t.Tokens, token => token.Role == ClamiTokenRole.Unparsed));
        Assert.All(results.Where(r => r.View is not null), r => Assert.Equal(3, r.View!.ViewScripts.Count));
    }
}
