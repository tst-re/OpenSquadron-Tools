using OpenSquadron.Core.Tests.Formats.Bundle;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq slb check</c> through <see cref="Program.Run"/>: sources, the root folder, output and exit codes, on
/// synthetic views in a game folder and in unpacked folders.
/// </summary>
public sealed class SlbCommandTests : IDisposable
{
    private const string Rogue = @"\SCOUNDREL\DATA\FETT\ROGUE\";

    private readonly string root = Path.Combine(Path.GetTempPath(), "osq-cli-tests-" + Guid.NewGuid().ToString("N"));

    public SlbCommandTests() => Directory.CreateDirectory(root);

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private static string[] ViewWithInclude() =>
        SlbSample.View([], enter: ["   CODE 1", "#include \"rogue\\\\lib.s\""]);

    private string Game(params (string Name, byte[] Data)[] files)
    {
        string game = Path.Combine(root, "game");
        Directory.CreateDirectory(game);
        var builder = new BundleBuilder();
        foreach ((string name, byte[] data) in files)
        {
            builder.Add(name, data);
        }

        File.WriteAllBytes(Path.Combine(game, "BUNDLE.000"), builder.Build());
        return game;
    }

    private string Unpacked(string folder, params (string Relative, byte[] Data)[] files)
    {
        string path = Path.Combine(root, folder);
        foreach ((string relative, byte[] data) in files)
        {
            string file = Path.Combine([path, .. relative.Split('/')]);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, data);
        }

        return path;
    }

    [Fact]
    public void Game_folder_passes()
    {
        string game = Game(
            (Rogue + "VIEW.SLB", SlbSample.Bytes(ViewWithInclude())), (Rogue + "LIB.S", "long x;"u8.ToArray()));

        (int code, string output, string error) = Run("slb", "check", game);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Equal($"Checked 2 files: 0 errors, 0 warnings.{Environment.NewLine}", output);
    }

    [Fact]
    public void Problems_are_listed_and_errors_fail_the_check()
    {
        string[] view = SlbSample.View([], enter: ["   CODE 1", "x = (1;"]);
        view[0] = "VIEW";
        string folder = Unpacked("unpacked", ("SCOUNDREL/DATA/FETT/ROGUE/VIEW.SLB", SlbSample.Bytes(view)));
        string path = Path.Combine(folder, "SCOUNDREL", "DATA", "FETT", "ROGUE", "VIEW.SLB");

        (int code, string output, string error) = Run("slb", "check", folder);

        Assert.Equal(Program.ExitError, code);
        Assert.Equal(
            [
                $"{path}:1:1: warning SLB014: The header line does not start with SWEETVIEW; the reader ignores it.",
                $"{path}:5:5: error SLB109: The '(' is never closed.",
                "Checked 1 file: 1 error, 1 warning.",
            ],
            output.TrimEnd().Split(Environment.NewLine));
        Assert.Equal($"error: 1 file with errors.{Environment.NewLine}", error);
    }

    [Fact]
    public void Earlier_source_replaces_a_file_of_a_later_one()
    {
        string game = Game(
            (Rogue + "VIEW.SLB", SlbSample.Bytes(ViewWithInclude())), (Rogue + "LIB.S", "x = (;"u8.ToArray()));
        string fix = Unpacked("fix", ("SCOUNDREL/DATA/FETT/ROGUE/LIB.S", "x = 1;"u8.ToArray()));

        (int code, string output, _) = Run("slb", "check", fix, game);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.StartsWith("Checked 2 files: 0 errors", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Single_file_finds_its_includes_through_the_root_folder()
    {
        string folder = Unpacked(
            "loose",
            ("work/view.slb", SlbSample.Bytes(ViewWithInclude())),
            ("SCOUNDREL/DATA/FETT/ROGUE/LIB.S", "long x;"u8.ToArray()));
        string file = Path.Combine(folder, "work", "view.slb");

        (int withoutRoot, string warnings, _) = Run("slb", "check", file);
        (int withRoot, string output, _) = Run("slb", "check", file, "--root", folder);

        Assert.Equal(Program.ExitSuccess, withoutRoot);
        Assert.Contains("warning SLB015", warnings, StringComparison.Ordinal);
        Assert.Equal(Program.ExitSuccess, withRoot);
        Assert.Equal($"Checked 1 file: 0 errors, 0 warnings.{Environment.NewLine}", output);
    }

    [Fact]
    public void Missing_source_is_an_error()
    {
        (int code, _, string error) = Run("slb", "check", Path.Combine(root, "gone"));

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: ", error, StringComparison.Ordinal);
        Assert.Contains("does not exist", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_root_folder_is_an_error()
    {
        string folder = Unpacked("unpacked", ("view.slb", SlbSample.Bytes(SlbSample.View([]))));

        (int code, _, string error) = Run("slb", "check", folder, "--root", Path.Combine(root, "gone"));

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("root folder", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Source_without_views_or_scripts_is_an_error()
    {
        string folder = Unpacked("other", ("readme.txt", "text"u8.ToArray()));

        (int code, _, string error) = Run("slb", "check", folder);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("hold no SLB file", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Check_without_a_source_prints_the_usage()
    {
        (int code, string output, string error) = Run("slb", "check");

        Assert.Equal(Program.ExitUsage, code);
        Assert.Empty(output);
        Assert.Contains("Required argument 'source' missing", error, StringComparison.Ordinal);
        Assert.Contains("--root", error, StringComparison.Ordinal);
    }
}
