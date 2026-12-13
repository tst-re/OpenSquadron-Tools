using System.Text.Json;
using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

public class BundleFolderTests
{
    private static BundleArchive Read(BundleBuilder builder) => BundleArchive.Read(builder.Build(), "test");

    [Fact]
    public void Unpack_writes_files_under_their_paths_and_the_manifest()
    {
        BundleBuilder builder = new BundleBuilder().Add(@"\DIR\A.BIN", 1, 2).Add(@"\DIR\SUB\B.BIN", 3).Add(@"\C", 4);
        BundleArchive bundle = Read(builder);
        using var temp = new TempFolder();
        string folder = Path.Combine(temp.Path, "out");

        BundleFolder.Unpack(bundle, folder);

        Assert.Equal([1, 2], File.ReadAllBytes(Path.Combine(folder, "DIR", "A.BIN")));
        Assert.Equal([3], File.ReadAllBytes(Path.Combine(folder, "DIR", "SUB", "B.BIN")));
        Assert.Equal([4], File.ReadAllBytes(Path.Combine(folder, "C")));
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "bundle.json")));
        JsonElement root = manifest.RootElement;
        Assert.Equal("bundle", root.GetProperty("format").GetString());
        Assert.Equal("data", root.GetProperty("kind").GetString());
        Assert.Equal(0xAA, root.GetProperty("xorKey").GetInt32());
        Assert.False(root.TryGetProperty("hashTable", out _));
        Assert.False(root.TryGetProperty("reserved01", out _));
        JsonElement[] entries = [.. root.GetProperty("entries").EnumerateArray()];
        Assert.Equal(bundle.Entries.Select(e => e.Name), entries.Select(e => e.GetProperty("name").GetString()));
        Assert.Equal(
            bundle.Entries.Select(e => e.DataOffset), entries.Select(e => e.GetProperty("dataOffset").GetInt32()));
        Assert.All(entries, e => Assert.False(e.TryGetProperty("dataLength", out _)));
        Assert.All(entries, e => Assert.False(e.TryGetProperty("nameTail", out _)));
    }

    [Fact]
    public void Manifest_keeps_name_tail_as_hex_without_trailing_zeros()
    {
        BundleArchive bundle = Read(new BundleBuilder().Add(@"\LONG.NAME", 1));
        bundle.Entries[0].NameTail[0] = 0xAB;
        bundle.Entries[0].NameTail[2] = 0x01;
        using var temp = new TempFolder();

        BundleFolder.Unpack(bundle, temp.Path);

        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(temp.Path, "bundle.json")));
        JsonElement entry = manifest.RootElement.GetProperty("entries")[0];
        Assert.Equal("AB0001", entry.GetProperty("nameTail").GetString());
    }

    [Fact]
    public void Directory_only_bundle_writes_only_the_manifest_with_lengths()
    {
        BundleArchive bundle = Read(new BundleBuilder { WithData = false }.Add(@"\A", 1, 2, 3));
        using var temp = new TempFolder();

        BundleFolder.Unpack(bundle, temp.Path);

        Assert.Equal(["bundle.json"], Directory.GetFileSystemEntries(temp.Path).Select(Path.GetFileName));
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(temp.Path, "bundle.json")));
        Assert.Equal("directoryOnly", manifest.RootElement.GetProperty("kind").GetString());
        Assert.Equal(3, manifest.RootElement.GetProperty("entries")[0].GetProperty("dataLength").GetInt32());
    }

    [Fact]
    public void Folder_with_files_is_refused()
    {
        BundleArchive bundle = Read(new BundleBuilder().Add(@"\A", 1));
        using var temp = new TempFolder();
        File.WriteAllText(Path.Combine(temp.Path, "taken"), "x");

        Assert.Throws<IOException>(() => BundleFolder.Unpack(bundle, temp.Path));
    }

    [Theory]
    [InlineData(@"\..\OUTSIDE")]
    [InlineData(@"\DIR\..\..\OUTSIDE")]
    [InlineData(@"..\OUTSIDE")]
    [InlineData(@"\.\A")]
    [InlineData(@"C:\WINDOWS\A")]
    [InlineData(@"\DIR\\A")]
    [InlineData(@"\DIR\")]
    [InlineData(@"\")]
    [InlineData(@"\A/B")]
    [InlineData(@"\A*")]
    public void Name_that_is_not_a_relative_path_is_rejected(string name)
    {
        BundleArchive bundle = Read(new BundleBuilder().Add(@"\OK", 1));
        bundle.Entries[0].Name = name;
        using var temp = new TempFolder();
        string folder = Path.Combine(temp.Path, "out");

        Assert.Throws<InvalidDataException>(() => BundleFolder.Unpack(bundle, folder));
        Assert.False(Directory.Exists(folder));
    }

    [Theory]
    [InlineData(@"\A\B", @"\a\b")]
    [InlineData(@"\A\B", @"A\B")]
    [InlineData(@"\A", @"\A\B")]
    [InlineData(@"\BUNDLE.JSON", @"\OTHER")]
    public void Names_that_clash_on_disk_are_rejected(string first, string second)
    {
        BundleArchive bundle = Read(new BundleBuilder().Add(@"\X", 1).Add(@"\Y", 2));
        bundle.Entries[0].Name = first;
        bundle.Entries[1].Name = second;
        using var temp = new TempFolder();
        string folder = Path.Combine(temp.Path, "out");

        Assert.Throws<IOException>(() => BundleFolder.Unpack(bundle, folder));
        Assert.False(Directory.Exists(folder));
    }
}
