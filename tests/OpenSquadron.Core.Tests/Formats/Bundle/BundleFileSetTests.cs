using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

/// <summary>
/// <see cref="BundleFileSet"/>: game paths, the order of the sources, game folders and folders on disk.
/// </summary>
public sealed class BundleFileSetTests : IDisposable
{
    private readonly TempFolder temp = new();

    public void Dispose() => temp.Dispose();

    private static BundleArchive Bundle(params (string Name, string Text)[] files)
    {
        var builder = new BundleBuilder();
        foreach ((string name, string text) in files)
        {
            builder.Add(name, System.Text.Encoding.ASCII.GetBytes(text));
        }

        return BundleArchive.Read(builder.Build(), "test");
    }

    private static string Text(GameFile? file) => System.Text.Encoding.ASCII.GetString(file!.Read());

    private string Write(string relative, string text)
    {
        string path = Path.Combine(temp.Path, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    [Theory]
    [InlineData(@"rogue\\scripts\\globals.s", @"\SCOUNDREL\DATA\FETT\ROGUE\SCRIPTS\GLOBALS.S")]
    [InlineData(@"\SCOUNDREL\DATA\FETT\rogue\ overlay.slb", @"\SCOUNDREL\DATA\FETT\ROGUE\ OVERLAY.SLB")]
    [InlineData(@"\scoundrel\data\fett\\\\a.s", @"\SCOUNDREL\DATA\FETT\A.S")]
    [InlineData("caf\u00e9.s", @"\SCOUNDREL\DATA\FETT\CAF" + "\u00e9.S")]
    public void Paths_become_entry_names(string path, string name)
    {
        Assert.Equal(name, BundleFileSet.ToEntryName(path));
    }

    [Fact]
    public void Earlier_source_wins()
    {
        var set = new BundleFileSet();
        set.AddBundle(Bundle((@"\SCOUNDREL\DATA\FETT\A.S", "first")), "BUNDLE.000");
        set.AddBundle(
            Bundle((@"\SCOUNDREL\DATA\FETT\A.S", "second"), (@"\SCOUNDREL\DATA\FETT\B.S", "b")), "BUNDLE.001");

        Assert.Equal("first", Text(set.Find("a.s")));
        Assert.Equal("BUNDLE.000/SCOUNDREL/DATA/FETT/A.S", set.Find(@"\scoundrel\data\fett\a.s")!.DisplayPath);
        Assert.Equal(
            ["BUNDLE.000/SCOUNDREL/DATA/FETT/A.S", "BUNDLE.001/SCOUNDREL/DATA/FETT/B.S"],
            set.List().Select(f => f.DisplayPath));
        Assert.Null(set.Find("c.s"));
    }

    [Fact]
    public void Folder_is_searched_ignoring_case_under_its_root()
    {
        Write(Path.Combine("SCOUNDREL", "Data", "fett", "Rogue", "view.slb"), "v");
        Write(Path.Combine("SCOUNDREL", "Data", "fett", "Rogue", "Scripts", "lib.s"), "s");
        string rogue = Path.Combine(temp.Path, "SCOUNDREL", "Data", "fett", "Rogue");
        var set = new BundleFileSet();
        set.AddPath(Path.Combine(rogue, "view.slb"), BundleFileSet.FindRoot(rogue));

        Assert.Equal("s", Text(set.Find(@"rogue\\scripts\\LIB.s")));
        Assert.Null(set.Find(@"rogue\scripts"));
        Assert.Equal(@"\SCOUNDREL\DATA\FETT\ROGUE\VIEW.SLB", Assert.Single(set.List()).Name);
    }

    [Fact]
    public void Root_is_the_folder_that_holds_scoundrel_or_the_one_above_it()
    {
        Write(Path.Combine("unpacked", "SCOUNDREL", "DATA", "FETT", "a.s"), "a");
        string unpacked = Path.Combine(temp.Path, "unpacked");

        Assert.Equal(Path.GetFullPath(unpacked), BundleFileSet.FindRoot(unpacked));
        Assert.Equal(
            Path.GetFullPath(unpacked),
            BundleFileSet.FindRoot(Path.Combine(unpacked, "SCOUNDREL", "DATA", "FETT", "a.s")));
        Assert.Null(BundleFileSet.FindRoot(temp.Path));
    }

    [Fact]
    public void File_without_a_root_has_no_name()
    {
        string path = Write("loose.slb", "v");
        var set = new BundleFileSet();
        set.AddPath(path, null);

        GameFile file = Assert.Single(set.List());
        Assert.Null(file.Name);
        Assert.False(set.HasNames);
    }

    [Fact]
    public void Game_folder_reads_its_bundles_in_order_and_the_data_of_directory_only_bundles()
    {
        File.WriteAllBytes(
            Path.Combine(temp.Path, "BUNDLE.000"),
            new BundleBuilder().Add(@"\SCOUNDREL\DATA\FETT\A.S", (byte)'0').Build());
        File.WriteAllBytes(
            Path.Combine(temp.Path, "BUNDLE.001"),
            new BundleBuilder { WithData = false }.Add(@"\SCOUNDREL\DATA\FETT\B.S", (byte)'1').Build());
        Directory.CreateDirectory(Path.Combine(temp.Path, "DATA"));
        File.WriteAllBytes(
            Path.Combine(temp.Path, "DATA", "BUNDLE.001"),
            new BundleBuilder().Add(@"\SCOUNDREL\DATA\FETT\B.S", (byte)'1').Build());
        File.WriteAllText(Path.Combine(temp.Path, "BUNDLE.002"), "not a bundle");
        File.WriteAllBytes(
            Path.Combine(temp.Path, "BUNDLE.003"),
            new BundleBuilder { WithData = false }.Add(@"\SCOUNDREL\DATA\FETT\C.S", (byte)'3').Build());
        File.WriteAllBytes(
            Path.Combine(temp.Path, "BUNDLE.005"),
            new BundleBuilder().Add(@"\SCOUNDREL\DATA\FETT\D.S", (byte)'5').Build());
        var set = new BundleFileSet();

        List<string> skipped = set.AddGameFolder(temp.Path);

        Assert.Equal(
            [
                "BUNDLE.002: skipped, not a bundle.",
                "BUNDLE.003: skipped, a directory-only bundle without DATA/BUNDLE.003.",
            ],
            skipped);
        Assert.Equal("1", Text(set.Find("b.s")));
        Assert.Equal(
            ["BUNDLE.000/SCOUNDREL/DATA/FETT/A.S", "BUNDLE.001/SCOUNDREL/DATA/FETT/B.S"],
            set.List().Select(f => f.DisplayPath));
    }
}
