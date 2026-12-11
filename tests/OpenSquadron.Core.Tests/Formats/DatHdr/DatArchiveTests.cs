using System.Buffers.Binary;
using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Core.Tests.Formats.DatHdr;

public class DatArchiveTests
{
    private static List<DatPackage> MakePackages()
    {
        var dir = new DatNode { Name = "dir", Flags = DatEntryAttributes.Directory };
        dir.Children.Add(
            new DatNode { Name = "inner.bin", Flags = DatEntryAttributes.Unknown02, Data = [1, 2, 3, 4, 5] });
        var first = new DatPackage { Name = "pkg" };
        first.Entries.Add(new DatNode { Name = "readme", Flags = DatEntryAttributes.Unknown02, Data = [9, 8, 7] });
        first.Entries.Add(dir);
        var second = new DatPackage { Name = "pkg2" };
        second.Entries.Add(new DatNode { Name = "only", Data = new byte[40] });
        return [first, second];
    }

    [Fact]
    public void Write_then_read_gives_the_same_tree_and_bytes()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());

        List<DatPackage> read = DatArchive.Read(hdr, dat);
        (byte[] hdr2, byte[] dat2) = DatArchive.Write(read);

        Assert.Equal(["pkg", "pkg2"], read.Select(p => p.Name));
        DatNode dir = read[0].Entries[1];
        Assert.True(dir.IsDirectory);
        Assert.Equal([1, 2, 3, 4, 5], dir.Children[0].Data);
        Assert.Equal(hdr, hdr2);
        Assert.Equal(dat, dat2);
    }

    [Fact]
    public void Write_aligns_files_and_directory_to_16_bytes()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());

        int dataStart = BinaryPrimitives.ReadInt32LittleEndian(dat);
        int secondFileOffset = BinaryPrimitives.ReadInt32LittleEndian(dat.AsSpan(dataStart + 2 * 32));

        Assert.Equal(16, BinaryPrimitives.ReadInt32LittleEndian(dat.AsSpan(dataStart)));
        Assert.Equal(32, secondFileOffset);
        Assert.Equal(0, dataStart % 16);
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(hdr.AsSpan(32 + 0x1C)) % 16);
    }

    [Fact]
    public void Gaps_beyond_alignment_are_kept()
    {
        List<DatPackage> packages = MakePackages();
        packages[0].Entries[1].Children[0].PadBefore = [0xAA, 0xBB];
        packages[0].Entries[1].PadEnd = [0xCC];
        (byte[] hdr, byte[] dat) = DatArchive.Write(packages);

        List<DatPackage> read = DatArchive.Read(hdr, dat);

        Assert.Equal([0xAA, 0xBB], read[0].Entries[1].Children[0].PadBefore);
        Assert.Equal([0xCC], read[0].Entries[1].PadEnd);
    }

    [Fact]
    public void Header_size_not_a_multiple_of_32_is_rejected()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());

        Assert.Throws<InvalidDataException>(() => DatArchive.Read(hdr.AsSpan(0, 31), dat));
    }

    [Fact]
    public void Truncated_data_file_is_rejected()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());

        for (int length = 0; length < dat.Length; length += 7)
        {
            int cut = length;
            Exception e = Assert.ThrowsAny<Exception>(() => DatArchive.Read(hdr, dat.AsSpan(0, cut)));
            Assert.True(e is InvalidDataException or NotSupportedException, $"length {cut}: {e.GetType().Name}");
        }
    }

    [Fact]
    public void Directory_offset_past_the_end_is_rejected()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());
        BinaryPrimitives.WriteInt32LittleEndian(dat, int.MaxValue);

        Assert.Throws<InvalidDataException>(() => DatArchive.Read(hdr, dat));
    }

    [Fact]
    public void Span_past_the_directory_is_rejected()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());
        int dataStart = BinaryPrimitives.ReadInt32LittleEndian(dat);
        BinaryPrimitives.WriteUInt16LittleEndian(dat.AsSpan(dataStart + 32 + 14), 32 * 100);

        Assert.Throws<InvalidDataException>(() => DatArchive.Read(hdr, dat));
    }

    [Fact]
    public void File_size_past_the_end_is_rejected()
    {
        (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());
        int dataStart = BinaryPrimitives.ReadInt32LittleEndian(dat);
        BinaryPrimitives.WriteInt32LittleEndian(dat.AsSpan(dataStart + 4), int.MaxValue);

        Assert.Throws<InvalidDataException>(() => DatArchive.Read(hdr, dat));
    }

    [Fact]
    public void Name_too_long_is_rejected_on_write()
    {
        List<DatPackage> packages = MakePackages();
        packages[0].Entries[0].Name = "sixteen_chars_xx";

        Assert.Throws<InvalidDataException>(() => DatArchive.Write(packages));
    }

    [Fact]
    public void Folder_round_trip_keeps_the_bytes()
    {
        string folder = Path.Combine(Path.GetTempPath(), "osq-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            (byte[] hdr, byte[] dat) = DatArchive.Write(MakePackages());
            DatFolder.Unpack(DatArchive.Read(hdr, dat), folder);

            (byte[] hdr2, byte[] dat2) = DatArchive.Write(DatFolder.Pack(folder));

            Assert.Equal(hdr, hdr2);
            Assert.Equal(dat, dat2);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
