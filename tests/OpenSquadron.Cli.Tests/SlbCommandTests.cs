using OpenSquadron.Core.Tests.Formats.Bundle;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq slb check</c> and <c>osq slb usages</c> through <see cref="Program.Run"/>: sources, the root
/// folder, output and exit codes, on synthetic views in a game folder and in unpacked folders.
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

    [Fact]
    public void Usages_are_listed_by_symbol()
    {
        string game = Game(
            (Rogue + "LIB.S", "long shared;"u8.ToArray()),
            (Rogue + "ONE.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode(
                "#include \"rogue\\\\lib.s\"", "shared = 1;", "ViewGoto(\"rogue\\\\\", \"two.slb\", 0);")))),
            (Rogue + "TWO.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode("shared++;")))));

        (int code, string output, string error) =
            Run("slb", "usages", "shared", game, "--view", @"rogue\one.slb");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Equal(
            [
                "variable of the view shared: 2 usages in one.slb",
                "BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/LIB.S:1:6: declaration: long shared;",
                "BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/ONE.SLB:7:1: write: shared = 1;",
                "",
                "unknown name shared: 1 usage in two.slb",
                "BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/TWO.SLB:6:1: read and write: shared++;",
                "",
                "Found 2 symbols with 3 usages in 2 views.",
                "",
            ],
            output.Split(Environment.NewLine));
    }

    [Fact]
    public void Usages_name_the_views_of_a_shared_place_that_not_all_use()
    {
        string[] include = SlbSample.FCode("#include \"rogue\\\\lib.s\"");
        string game = Game(
            (Rogue + "LIB.S", "public long shared;"u8.ToArray()),
            (Rogue + "ONE.SLB", SlbSample.Bytes(SlbSample.View([], enter: include))),
            (Rogue + "TWO.SLB", SlbSample.Bytes(SlbSample.View([], enter: include))),
            (Rogue + "THREE.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode("shared = 1;")))));

        (int code, string output, _) = Run("slb", "usages", "shared", game,
            "--view", @"rogue\one.slb", "--view", @"rogue\two.slb", "--view", @"rogue\three.slb");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("public variable shared: 2 usages in all 3 views", output, StringComparison.Ordinal);
        Assert.Contains("declaration: public long shared; [one.slb, two.slb]", output, StringComparison.Ordinal);
        Assert.Contains($"write: shared = 1;{Environment.NewLine}", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Usages_of_a_name_no_script_has_are_an_error_after_the_gaps()
    {
        string game = Game((Rogue + "ONE.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode(
            "x = = 1;", "ViewGoto(\"rogue\\\\\", \"gone.slb\", 0);", "ViewGoto(file, file, 0);")))));

        (int code, string output, string error) =
            Run("slb", "usages", "nothing", game, "--view", @"rogue\one.slb");

        Assert.Equal(Program.ExitError, code);
        Assert.Contains(@"The view 'rogue\gone.slb' does not exist.", output, StringComparison.Ordinal);
        Assert.Contains("ONE.SLB:8:1: note: The view this call opens", output, StringComparison.Ordinal);
        Assert.Contains("note: The view has 1 error, so usages may be missing", output, StringComparison.Ordinal);
        Assert.Contains("No script of the 1 view uses 'nothing'.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Usages_without_a_view_to_start_from_are_an_error()
    {
        string game = Game((Rogue + "ONE.SLB", SlbSample.Bytes(SlbSample.View([]))));

        (int code, _, string error) = Run("slb", "usages", "x", game);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("none of the views to start from", error, StringComparison.Ordinal);
        Assert.Contains("rogueLogin_P.slb", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Usages_in_a_layer_name_the_view_also_when_the_file_names_are_alike()
    {
        string overlay = Rogue + " preview.slb";
        string game = Game(
            (Rogue + "PREVIEW.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode("shared = 1;")))),
            (Rogue + "VIEW.SLB", SlbSample.Bytes(SlbSample.View(
                [], enter: SlbSample.FCode("public long shared;"), overlay: overlay))),
            (Rogue + "OTHER.SLB", SlbSample.Bytes(SlbSample.View(
                [], enter: SlbSample.FCode("long shared;"), overlay: overlay))),
            (Rogue + "THIRD.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode("shared = 2;")))));

        (int code, string output, _) = Run("slb", "usages", "PREVIEW.SLB", game,
            "--view", @"rogue\view.slb", "--view", @"rogue\other.slb");
        (_, string names, _) = Run("slb", "usages", "shared", game,
            "--view", @"rogue\view.slb", "--view", @"rogue\other.slb", "--view", @"rogue\third.slb");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("view preview.slb: 2 usages in all 2 views", output, StringComparison.Ordinal);
        Assert.Contains("PREVIEW.SLB:6:1: write: shared = 1; [view.slb]", names, StringComparison.Ordinal);
    }

    [Fact]
    public void Origins_are_listed_below_each_usage()
    {
        string game = Game((Rogue + "ONE.SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode(
            "long place(long item, long x) { }",
            "long x, box = obj_ObjectFind(\"box\");",
            "obj_ObjectGetVal(box, OBJECT_GETVAL_bounds, &x, 0, 0, 0);",
            "place(box, x + 5);",
            "place(NULL, ctl_MouseGetX());")))));

        (int code, string output, string error) =
            Run("slb", "usages", "place", game, "--view", @"rogue\one.slb", "--origins");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Equal(
            [
                "procedure place: 3 usages in one.slb",
                "BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/ONE.SLB:6:6: declaration: long place(long item, long x) { }",
                "BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/ONE.SLB:9:1: call: place(box, x + 5);",
                "    argument 1 (item) from game: obj_ObjectFind(\"box\") at ONE.SLB:7:15",
                "    argument 2 (x) from number: 5; bounds of an object: ONE.SLB:8:1",
                "BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/ONE.SLB:10:1: call: place(NULL, ctl_MouseGetX());",
                "    argument 1 (item) from constant: NULL",
                "    argument 2 (x) from mouse: ONE.SLB:10:13",
                "",
                "Found 1 symbol with 3 usages in 1 view.",
                "",
            ],
            output.Split(Environment.NewLine));
    }

    [Fact]
    public void Origins_in_files_with_one_name_are_given_with_their_paths()
    {
        string[] Lines(string first) => SlbSample.FCode(first, "all = ctl_MouseGetX();");
        string game = Game(
            (Rogue + "A.SLB", SlbSample.Bytes(SlbSample.View([], enter: Lines("public long all;")))),
            (Rogue + "SUB\\A.SLB", SlbSample.Bytes(SlbSample.View([], enter: Lines("GetTime(all);")))));

        (_, string output, _) = Run("slb", "usages", "GetTime", game,
            "--view", @"rogue\a.slb", "--view", @"rogue\sub\a.slb", "--origins");

        Assert.Contains(
            "ROGUE/A.SLB:7:7, BUNDLE.000/SCOUNDREL/DATA/FETT/ROGUE/SUB/A.SLB:7:7", output, StringComparison.Ordinal);
    }
}
