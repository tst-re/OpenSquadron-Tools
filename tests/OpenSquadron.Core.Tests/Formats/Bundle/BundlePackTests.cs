using System.Buffers.Binary;
using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

public class BundlePackTests
{
    private static BundleBuilder Sample(bool withData = true) => new BundleBuilder { WithData = withData }
        .Add(@"\DIR\FIRST.BIN", 1, 2, 3)
        .Add(@"\DIR\SUB\SECOND.TXT", 4, 5)
        .Add(@"\THIRD", 6);

    private static string Unpack(byte[] bytes, TempFolder temp)
    {
        string folder = Path.Combine(temp.Path, "unpacked");
        BundleFolder.Unpack(BundleArchive.Read(bytes, "test"), folder);
        return folder;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unpack_then_pack_gives_the_same_bytes(bool withData)
    {
        BundleBuilder builder = Sample(withData);
        byte[] bytes = builder.Build();
        bytes[builder.EntriesOffset + 150] = 0x33; // name tail
        using var temp = new TempFolder();

        Assert.Equal(bytes, BundleFolder.Pack(Unpack(bytes, temp)).Write());
    }

    [Fact]
    public void Changed_file_is_packed_with_its_new_size()
    {
        using var temp = new TempFolder();
        string folder = Unpack(Sample().Build(), temp);
        File.WriteAllBytes(Path.Combine(folder, "DIR", "FIRST.BIN"), [9, 9, 9, 9, 9, 9, 9]);

        BundleArchive bundle = BundleArchive.Read(BundleFolder.Pack(folder).Write(), "packed");

        Assert.Equal([9, 9, 9, 9, 9, 9, 9], bundle.Entries.Single(e => e.Name == @"\DIR\FIRST.BIN").Data);
        Assert.Equal([4, 5], bundle.Entries.Single(e => e.Name == @"\DIR\SUB\SECOND.TXT").Data);
    }

    [Fact]
    public void Manifest_decides_which_files_are_packed()
    {
        using var temp = new TempFolder();
        string folder = Unpack(Sample().Build(), temp);
        File.WriteAllBytes(Path.Combine(folder, "EXTRA.BIN"), [1]);

        BundleArchive bundle = BundleFolder.Pack(folder);

        Assert.Equal(3, bundle.Entries.Count);
        Assert.DoesNotContain(bundle.Entries, e => e.Name == @"\EXTRA.BIN");
    }

    [Fact]
    public void File_listed_in_the_manifest_must_exist()
    {
        using var temp = new TempFolder();
        string folder = Unpack(Sample().Build(), temp);
        File.Delete(Path.Combine(folder, "THIRD"));

        Assert.Throws<IOException>(() => BundleFolder.Pack(folder));
    }

    [Fact]
    public void Manifest_with_a_bad_name_tail_is_refused()
    {
        using var temp = new TempFolder();
        string folder = Path.Combine(temp.Path, "in");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "A"), [1]);
        File.WriteAllText(
            Path.Combine(folder, "bundle.json"),
            """
            {"format":"bundle","version":1,"kind":"data","hashMode":12,"slotCount":16,"xorKey":170,
             "entries":[{"name":"\\A","dataOffset":0,"nameTail":"XY"}]}
            """);

        Assert.Throws<InvalidDataException>(() => BundleFolder.Pack(folder));
    }

    [Fact]
    public void Folder_without_manifest_packs_every_file_in_upper_case()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(Path.Combine(temp.Path, "Dir", "Sub"));
        File.WriteAllBytes(Path.Combine(temp.Path, "Dir", "Sub", "file.bin"), [1, 2]);
        File.WriteAllBytes(Path.Combine(temp.Path, "Top.txt"), [3]);

        BundleArchive bundle = BundleArchive.Read(BundleFolder.Pack(temp.Path).Write(), "packed");

        Assert.Equal(BundleKind.Data, bundle.Kind);
        Assert.Equal(BundleFolder.DefaultHashMode, bundle.HashMode);
        Assert.Equal(BundleFolder.DefaultSlotCount, bundle.SlotCount);
        Assert.Equal(BundleFolder.DefaultXorKey, bundle.XorKey);
        Assert.Equal([1, 2], bundle.Entries.Single(e => e.Name == @"\DIR\SUB\FILE.BIN").Data);
        Assert.Equal([3], bundle.Entries.Single(e => e.Name == @"\TOP.TXT").Data);
        Assert.Equal(bundle.BuildHashTable(), bundle.HashTable);
        Assert.True(bundle.HasContiguousData());
    }

    [Fact]
    public void Unpack_refuses_data_with_a_gap()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        int lastEntry = builder.EntriesOffset; // the first entry's data is the last in BNDT
        int offset = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(lastEntry + 0xCC));
        int length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(lastEntry + 0xC8));
        Assert.True(length > 0 && offset > 0);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(lastEntry + 0xC8), length - 1);
        using var temp = new TempFolder();

        Assert.Throws<NotSupportedException>(() => Unpack(bytes, temp));
    }

    [Fact]
    public void Unpack_refuses_overlapping_data()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(builder.EntriesOffset + 0xCC), 0);
        BinaryPrimitives.WriteInt32LittleEndian(
            bytes.AsSpan(builder.EntriesOffset + BundleArchive.EntrySize + 0xCC), 0);
        using var temp = new TempFolder();

        Assert.Throws<NotSupportedException>(() => Unpack(bytes, temp));
    }
}
