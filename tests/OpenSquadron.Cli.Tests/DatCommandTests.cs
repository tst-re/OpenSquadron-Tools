using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq dat</c> through <see cref="Program.Run"/>: arguments, exit codes and output on a synthetic archive.
/// </summary>
public sealed class DatCommandTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "osq-cli-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _data;
    private readonly byte[] _hdr;
    private readonly byte[] _dat;

    public DatCommandTests()
    {
        var dir = new DatNode { Name = "dir", Flags = DatEntryAttributes.Directory };
        dir.Children.Add(
            new DatNode { Name = "inner.bin", Flags = DatEntryAttributes.Unknown02, Data = [1, 2, 3, 4, 5] });
        var package = new DatPackage { Name = "pkg" };
        package.Entries.Add(new DatNode { Name = "readme", Flags = DatEntryAttributes.Unknown02, Data = [9, 8, 7] });
        package.Entries.Add(dir);
        (_hdr, _dat) = DatArchive.Write([package]);

        _data = Path.Combine(_root, "data");
        Directory.CreateDirectory(_data);
        File.WriteAllBytes(Path.Combine(_data, "DATA.HDR"), _hdr);
        File.WriteAllBytes(Path.Combine(_data, "DATA.DAT"), _dat);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void List_prints_the_tree_with_sizes_and_flags()
    {
        (int code, string output, string error) = Run("dat", "list", _data);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Equal(
            [
                "pkg/",
                "  readme                    3  flags 0x02",
                "  dir/",
                "    inner.bin                 5  flags 0x02",
            ],
            output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Empty(error);
    }

    [Fact]
    public void Unpack_then_pack_gives_the_same_bytes()
    {
        string unpacked = Path.Combine(_root, "unpacked");
        string packed = Path.Combine(_root, "packed");

        Assert.Equal(Program.ExitSuccess, Run("dat", "unpack", _data, unpacked).Code);
        (int code, string output, _) = Run("dat", "pack", unpacked, packed);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.StartsWith($"Packed 1 packages to {packed}", output, StringComparison.Ordinal);
        Assert.Equal(_hdr, File.ReadAllBytes(Path.Combine(packed, "DATA.HDR")));
        Assert.Equal(_dat, File.ReadAllBytes(Path.Combine(packed, "DATA.DAT")));
    }

    [Fact]
    public void Missing_archive_is_an_error_on_standard_error()
    {
        (int code, string output, string error) = Run("dat", "list", Path.Combine(_root, "missing"));

        Assert.Equal(Program.ExitError, code);
        Assert.Empty(output);
        Assert.StartsWith("error: ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Unpack_into_a_folder_with_files_is_an_error()
    {
        File.WriteAllText(Path.Combine(_root, "taken.txt"), "x");

        (int code, _, string error) = Run("dat", "unpack", _data, _root);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("is not empty", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData]
    [InlineData("dat")]
    [InlineData("dat", "list")]
    [InlineData("dat", "list", "a", "b")]
    [InlineData("dat", "unpack", "a")]
    [InlineData("dat", "copy", "a")]
    [InlineData("nothing", "list", "a")]
    public void Wrong_arguments_print_the_usage_on_standard_error(params string[] args)
    {
        (int code, string output, string error) = Run(args);

        Assert.Equal(Program.ExitUsage, code);
        Assert.Empty(output);
        Assert.Contains("Usage:", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("dat", "--help")]
    [InlineData("dat", "pack", "-h")]
    public void Help_goes_to_standard_output(params string[] args)
    {
        (int code, string output, string error) = Run(args);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("Usage:", output, StringComparison.Ordinal);
        Assert.Empty(error);
    }
}