using System.Text.Json;
using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Tests.Formats.Hmt;
using OpenSquadron.Core.Tests.Formats.Hob;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq model export</c> through <see cref="Program.Run"/>: sources, formats, options, files and output on a
/// synthetic game folder with the model <c>data/crafts/ship</c> and a HOB file without its HMT file.
/// </summary>
public sealed class ModelCommandTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "osq-cli-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string game;
    private readonly byte[] hob = HobSample.Build()[..HobSample.Size];
    private readonly byte[] hmt = HmtSample.Build();

    public ModelCommandTests()
    {
        var crafts = new DatNode { Name = "crafts", Flags = DatEntryAttributes.Directory };
        crafts.Children.Add(new DatNode { Name = "ship_HOB", Flags = DatEntryAttributes.Unknown02, Data = hob });
        crafts.Children.Add(new DatNode { Name = "ship_HMT", Flags = DatEntryAttributes.Unknown02, Data = hmt });
        crafts.Children.Add(new DatNode { Name = "lonely_HOB", Flags = DatEntryAttributes.Unknown02, Data = hob });
        var package = new DatPackage { Name = "data" };
        package.Entries.Add(crafts);
        (byte[] hdr, byte[] dat) = DatArchive.Write([package]);

        game = Path.Combine(root, "game");
        string data = Path.Combine(game, "DATA", "OUT");
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(data, "DATA.HDR"), hdr);
        File.WriteAllBytes(Path.Combine(data, "DATA.DAT"), dat);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private static string[] Files(string folder) =>
        [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)];

    [Fact]
    public void Export_writes_gltf_per_object_with_textures()
    {
        string folder = Path.Combine(root, "out");

        (int code, string output, string error) = Run("model", "export", game, folder);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Equal(
            ["data/crafts/ship/ship.bin", "data/crafts/ship/ship.gltf", "data/crafts/ship/textures/hull.png"],
            Files(folder));
        Assert.Contains("data/crafts/lonely: skipped, no lonely_HMT beside it.", output, StringComparison.Ordinal);
        Assert.Contains("data/crafts/ship: 1 object, 1 texture.", output, StringComparison.Ordinal);
        Assert.Contains($"Exported 1 model, 1 object to {folder}.", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Obj_format_writes_obj_and_mtl()
    {
        string folder = Path.Combine(root, "out");

        Assert.Equal(Program.ExitSuccess, Run("model", "export", game, folder, "--format", "obj").Code);

        Assert.Equal(
            ["data/crafts/ship/ship.mtl", "data/crafts/ship/ship.obj", "data/crafts/ship/textures/hull.png"],
            Files(folder));
        Assert.Contains(
            "map_Kd textures/hull.png", File.ReadAllText(Path.Combine(folder, "data", "crafts", "ship", "ship.mtl")));
    }

    [Fact]
    public void Missing_level_skips_the_object()
    {
        string folder = Path.Combine(root, "out");

        (int code, string output, _) = Run("model", "export", game, folder, "--lod", "2");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains(
            "data/crafts/ship: 0 objects, 0 textures; skipped ship (no LOD 2).", output, StringComparison.Ordinal);
        Assert.Contains("Exported 0 models, 0 objects", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Level_one_exports_its_own_meshes()
    {
        string folder = Path.Combine(root, "out");

        (int code, string output, _) = Run("model", "export", game, folder, "--lod", "1");

        Assert.Equal(Program.ExitSuccess, code);
        // The level 1 triangle of the sample uses the textured material 0.
        Assert.Contains("data/crafts/ship: 1 object, 1 texture.", output, StringComparison.Ordinal);
        Assert.Equal(3, IndexCount(Path.Combine(folder, "data", "crafts", "ship", "ship.gltf")));
    }

    [Fact]
    public void Level_zero_exports_the_scene_meshes()
    {
        string folder = Path.Combine(root, "out");

        Assert.Equal(Program.ExitSuccess, Run("model", "export", game, folder).Code);

        // A quad and a triangle.
        Assert.Equal(9, IndexCount(Path.Combine(folder, "data", "crafts", "ship", "ship.gltf")));
    }

    private static int IndexCount(string gltf)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(gltf));
        JsonElement json = document.RootElement;
        JsonElement accessors = json.GetProperty("accessors");
        return json.GetProperty("meshes").EnumerateArray()
            .SelectMany(m => m.GetProperty("primitives").EnumerateArray())
            .Sum(p => accessors[p.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32());
    }

    [Theory]
    [InlineData("ship")]
    [InlineData("SHIP")]
    [InlineData("data/crafts/ship")]
    [InlineData("crafts\\ship")]
    public void Model_option_selects_by_name_or_path(string name)
    {
        string folder = Path.Combine(root, "out");

        (int code, string output, _) = Run("model", "export", game, folder, "--model", name);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.DoesNotContain("lonely", output, StringComparison.Ordinal);
        Assert.Contains("Exported 1 model", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_model_is_an_error()
    {
        (int code, _, string error) = Run("model", "export", game, Path.Combine(root, "out"), "--model", "hip");

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("has no model 'hip'", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ship_HOB")]
    [InlineData("ship_HMT")]
    public void Single_file_exports_its_model(string file)
    {
        string files = Path.Combine(root, "files");
        Directory.CreateDirectory(files);
        File.WriteAllBytes(Path.Combine(files, "ship_HOB"), hob);
        File.WriteAllBytes(Path.Combine(files, "ship_HMT"), hmt);
        string folder = Path.Combine(root, "out");

        (int code, _, _) = Run("model", "export", Path.Combine(files, file), folder);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Equal(["ship/ship.bin", "ship/ship.gltf", "ship/textures/hull.png"], Files(folder));
    }

    [Fact]
    public void Unpacked_folder_exports_like_the_game_folder()
    {
        string unpacked = Path.Combine(root, "unpacked");
        Assert.Equal(Program.ExitSuccess, Run("dat", "unpack", Path.Combine(game, "DATA", "OUT"), unpacked).Code);
        string fromGame = Path.Combine(root, "a");
        string fromUnpacked = Path.Combine(root, "b");

        Assert.Equal(Program.ExitSuccess, Run("model", "export", game, fromGame).Code);
        Assert.Equal(Program.ExitSuccess, Run("model", "export", unpacked, fromUnpacked).Code);

        Assert.Equal(Files(fromGame), Files(fromUnpacked));
        foreach (string file in Files(fromGame))
        {
            Assert.Equal(
                File.ReadAllBytes(Path.Combine(fromGame, file)), File.ReadAllBytes(Path.Combine(fromUnpacked, file)));
        }
    }

    [Fact]
    public void Damaged_model_is_an_error_with_its_path()
    {
        string files = Path.Combine(root, "files");
        Directory.CreateDirectory(files);
        File.WriteAllBytes(Path.Combine(files, "ship_HOB"), hob[..16]);
        File.WriteAllBytes(Path.Combine(files, "ship_HMT"), hmt);

        (int code, _, string error) =
            Run("model", "export", Path.Combine(files, "ship_HOB"), Path.Combine(root, "out"));

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: ship_HOB: ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Other_file_or_non_empty_output_is_an_error()
    {
        string other = Path.Combine(root, "other.txt");
        File.WriteAllText(other, "x");

        (int fileCode, _, string fileError) = Run("model", "export", other, Path.Combine(root, "out"));
        (int outCode, _, string outError) = Run("model", "export", game, root);

        Assert.Equal(Program.ExitError, fileCode);
        Assert.Contains("is not a HOB or HMT file", fileError, StringComparison.Ordinal);
        Assert.Equal(Program.ExitError, outCode);
        Assert.Contains("is not empty", outError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("model", "export", "a")]
    [InlineData("model", "export", "a", "b", "--lod", "4")]
    [InlineData("model", "export", "a", "b", "--lod", "-1")]
    [InlineData("model", "export", "a", "b", "--format", "fbx")]
    [InlineData("model", "list", "a")]
    public void Wrong_arguments_print_the_usage(params string[] args)
    {
        (int code, string output, string error) = Run(args);

        Assert.Equal(Program.ExitUsage, code);
        Assert.Empty(output);
        Assert.Contains("Usage:", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Help_lists_the_options()
    {
        (int code, string output, _) = Run("model", "export", "--help");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("--format", output, StringComparison.Ordinal);
        Assert.Contains("--lod", output, StringComparison.Ordinal);
        Assert.Contains("--model", output, StringComparison.Ordinal);
    }
}
