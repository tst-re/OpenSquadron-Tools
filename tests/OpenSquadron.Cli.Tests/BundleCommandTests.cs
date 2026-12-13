using OpenSquadron.Core.Tests.Formats.Bundle;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq bundle</c> through <see cref="Program.Run"/> on synthetic bundles.
/// </summary>
public sealed class BundleCommandTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "osq-cli-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _bundle;
    private readonly string _directoryOnly;

    public BundleCommandTests()
    {
        Directory.CreateDirectory(_root);
        _bundle = Path.Combine(_root, "BUNDLE.000");
        File.WriteAllBytes(_bundle, new BundleBuilder().Add(@"\DIR\A.BIN", 1, 2, 3).Add(@"\B", 4).Build());
        _directoryOnly = Path.Combine(_root, "BUNDLE.001");
        File.WriteAllBytes(_directoryOnly, new BundleBuilder { WithData = false }.Add(@"\C", 5, 6).Build());
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private static string[] Lines(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void List_prints_the_kind_and_every_entry_with_its_size()
    {
        (int code, string output, string error) = Run("bundle", "list", _bundle);

        Assert.Equal(Program.ExitSuccess, code);
        string[] lines = Lines(output);
        Assert.Equal("BUNDLE.000: data bundle, 2 files", lines[0]);
        Assert.Contains($"  {@"\DIR\A.BIN",-56} {3,10}", lines);
        Assert.Contains($"  {@"\B",-56} {1,10}", lines);
        Assert.Equal(3, lines.Length);
        Assert.Empty(error);
    }

    [Fact]
    public void List_names_a_directory_only_bundle()
    {
        (int code, string output, _) = Run("bundle", "list", _directoryOnly);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.StartsWith("BUNDLE.001: directory-only bundle, 1 files", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Unpack_writes_the_files_and_the_manifest()
    {
        string folder = Path.Combine(_root, "out");

        (int code, string output, _) = Run("bundle", "unpack", _bundle, folder);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Equal($"Unpacked 2 files to {folder}.", Lines(output)[0]);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(Path.Combine(folder, "DIR", "A.BIN")));
        Assert.True(File.Exists(Path.Combine(folder, "bundle.json")));
    }

    [Fact]
    public void Unpack_of_a_directory_only_bundle_writes_the_manifest()
    {
        string folder = Path.Combine(_root, "out");

        (int code, string output, _) = Run("bundle", "unpack", _directoryOnly, folder);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("no data", output, StringComparison.Ordinal);
        Assert.Equal(["bundle.json"], Directory.GetFileSystemEntries(folder).Select(Path.GetFileName));
    }

    [Fact]
    public void File_that_is_not_a_bundle_is_an_error()
    {
        string file = Path.Combine(_root, "BUNDLE.003");
        File.WriteAllBytes(file, [(byte)'i', (byte)'f', (byte)'p', (byte)'r', 0, 0, 0, 0]);

        (int code, string output, string error) = Run("bundle", "list", file);

        Assert.Equal(Program.ExitError, code);
        Assert.Empty(output);
        Assert.Equal("error: BUNDLE.003: not a bundle (no BUND id at the start).", error.TrimEnd());
    }

    [Fact]
    public void Pack_after_unpack_gives_the_same_file()
    {
        string folder = Path.Combine(_root, "out");
        string packed = Path.Combine(_root, "packed", "BUNDLE.000");
        Assert.Equal(Program.ExitSuccess, Run("bundle", "unpack", _bundle, folder).Code);

        (int code, string output, string error) = Run("bundle", "pack", folder, packed);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.StartsWith($"Packed 2 files to {packed} (", output, StringComparison.Ordinal);
        Assert.Empty(error);
        Assert.Equal(File.ReadAllBytes(_bundle), File.ReadAllBytes(packed));
    }

    [Fact]
    public void Pack_of_a_missing_folder_is_an_error()
    {
        (int code, _, string error) = Run("bundle", "pack", Path.Combine(_root, "missing"), Path.Combine(_root, "x"));

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Pack_of_a_lower_case_name_is_an_error()
    {
        string folder = Path.Combine(_root, "out");
        Assert.Equal(Program.ExitSuccess, Run("bundle", "unpack", _bundle, folder).Code);
        string manifest = Path.Combine(folder, "bundle.json");
        File.WriteAllText(manifest, File.ReadAllText(manifest).Replace(@"\\B", @"\\b", StringComparison.Ordinal));
        File.Move(Path.Combine(folder, "B"), Path.Combine(folder, "b.tmp"));
        File.Move(Path.Combine(folder, "b.tmp"), Path.Combine(folder, "b"));

        (int code, _, string error) = Run("bundle", "pack", folder, Path.Combine(_root, "x"));

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("lower-case", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("bundle")]
    [InlineData("bundle", "list")]
    [InlineData("bundle", "unpack", "a")]
    [InlineData("bundle", "pack", "a")]
    [InlineData("bundle", "pack", "a", "b", "c")]
    public void Wrong_arguments_print_the_usage(params string[] args)
    {
        (int code, _, string error) = Run(args);

        Assert.Equal(Program.ExitUsage, code);
        Assert.Contains("Usage:", error, StringComparison.Ordinal);
    }
}
