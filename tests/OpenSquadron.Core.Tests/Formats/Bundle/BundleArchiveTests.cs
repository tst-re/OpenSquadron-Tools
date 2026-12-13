using System.Buffers.Binary;
using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

public class BundleArchiveTests
{
    private static BundleBuilder Sample(bool withData = true) => new BundleBuilder { WithData = withData }
        .Add(@"\DIR\FIRST.BIN", 1, 2, 3)
        .Add(@"\DIR\SUB\SECOND.TXT", 4, 5)
        .Add(@"\THIRD", 6)
        .Add(@"\DIR\EMPTY.DAT");

    private static void WriteInt32(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);

    private static InvalidDataException ReadFails(byte[] bytes) =>
        Assert.Throws<InvalidDataException>(() => BundleArchive.Read(bytes, "test"));

    [Fact]
    public void Read_gives_header_entries_and_data()
    {
        BundleBuilder builder = Sample();

        BundleArchive bundle = BundleArchive.Read(builder.Build(), "test");

        Assert.Equal(BundleKind.Data, bundle.Kind);
        Assert.Equal(0x0C, bundle.HashMode);
        Assert.Equal(16, bundle.SlotCount);
        Assert.Equal(0xAA, bundle.XorKey);
        Assert.Equal(builder.SortedFiles().Select(f => f.Name), bundle.Entries.Select(e => e.Name));
        foreach ((string name, byte[] data) in builder.Files)
        {
            BundleEntry entry = bundle.Entries.Single(e => e.Name == name);
            Assert.Equal(data, entry.Data);
            Assert.Equal(data.Length, entry.DataLength);
        }

        Assert.Equal(bundle.BuildHashTable(), bundle.HashTable);
    }

    [Fact]
    public void Directory_only_bundle_has_entries_without_data()
    {
        BundleArchive bundle = BundleArchive.Read(Sample(withData: false).Build(), "test");

        Assert.Equal(BundleKind.DirectoryOnly, bundle.Kind);
        Assert.Equal(4, bundle.Entries.Count);
        Assert.All(bundle.Entries, e => Assert.Null(e.Data));
        Assert.Equal(3, bundle.Entries.Single(e => e.Name == @"\DIR\FIRST.BIN").DataLength);
    }

    [Fact]
    public void Sum_hash_bundle_is_read()
    {
        BundleBuilder builder = new BundleBuilder { HashMode = 0, SlotCount = 4 }
            .Add(@"\A", 1)
            .Add(@"\B", 2)
            .Add(@"\C");

        BundleArchive bundle = BundleArchive.Read(builder.Build(), "test");

        Assert.Equal(3, bundle.Entries.Count);
        Assert.Equal([2], bundle.Entries.Single(e => e.Name == @"\B").Data);
    }

    [Fact]
    public void Name_tail_and_reserved_fields_are_kept()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        int entry = builder.EntriesOffset;
        bytes[entry + 150] = 0x55;
        bytes[entry + 0xD0 + 3] = 7;
        bytes[BundleBuilder.HeaderOffset + 0x01] = 9;
        bytes[BundleBuilder.HeaderOffset + 0x0F + 18] = 8;

        BundleArchive bundle = BundleArchive.Read(bytes, "test");

        BundleEntry first = bundle.Entries[0];
        Assert.Equal(BundleEntry.NameFieldSize - first.Name.Length - 1, first.NameTail.Length);
        Assert.Equal(0x55, first.NameTail[150 - first.Name.Length - 1]);
        Assert.Equal(7, first.ReservedD0[3]);
        Assert.Equal(9, bundle.Reserved01[0]);
        Assert.Equal(8, bundle.Reserved0F[18]);
    }

    [Theory]
    [InlineData("A", 0x0C, 1u ^ ((0xABCDu * 37) + 'A'))]
    [InlineData("a", 0x0C, 1u ^ ((0xABCDu * 37) + 'A'))]
    [InlineData("Ab", 0, 2u + 'A' + 'B')]
    [InlineData("é", 0, 0xFFFFFFEAu)] // 1 + (-23): 0xE9 is a negative signed char.
    public void Hash_matches_the_engine(string path, byte hashMode, uint expected) =>
        Assert.Equal(expected, BundleHash.Compute(path, hashMode));

    [Fact]
    public void File_without_bund_id_is_not_a_bundle()
    {
        byte[] bytes = Sample().Build();
        bytes[0] = (byte)'X';

        Assert.Contains("not a bundle", ReadFails(bytes).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(15)]
    [InlineData(100)]
    public void Truncated_file_is_rejected(int length) => ReadFails(Sample().Build()[..length]);

    [Fact]
    public void Truncated_data_is_rejected()
    {
        byte[] bytes = Sample().Build();
        byte[] cut = bytes[..^2];
        BinaryPrimitives.WriteUInt32BigEndian(cut.AsSpan(4), (uint)(cut.Length - 8));

        ReadFails(cut);
    }

    [Theory]
    [InlineData(8, "BNHD")]
    [InlineData(4, "BUND length")]
    public void Bad_chunk_header_is_rejected(int offset, string what)
    {
        byte[] bytes = Sample().Build();
        bytes[offset] ^= 0xFF;

        Assert.Contains(what, ReadFails(bytes).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Bad_bndt_id_is_rejected()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        bytes[builder.EntriesOffset + (4 * BundleArchive.EntrySize)] = (byte)'X';

        Assert.Contains("BNDT", ReadFails(bytes).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(0x21u)]
    [InlineData(0x7FFFFFFFu)]
    [InlineData(0xFFFFFFFFu)]
    public void Bnhd_length_out_of_range_is_rejected(uint length)
    {
        byte[] bytes = Sample().Build();
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(12), length);

        ReadFails(bytes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-16)]
    [InlineData(3)]
    [InlineData(0x20000)]
    [InlineData(int.MinValue)]
    public void Bad_slot_count_is_rejected(int slotCount)
    {
        byte[] bytes = Sample().Build();
        WriteInt32(bytes, BundleBuilder.HeaderOffset + 0x06, slotCount);

        ReadFails(bytes);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    [InlineData(0xFFFF)]
    [InlineData(0x10000)]
    [InlineData(int.MaxValue)]
    public void Entry_count_that_does_not_fit_the_directory_is_rejected(int entryCount)
    {
        byte[] bytes = Sample().Build();
        WriteInt32(bytes, BundleBuilder.HeaderOffset + 0x0A, entryCount);

        ReadFails(bytes);
    }

    [Fact]
    public void Name_without_terminator_is_rejected()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        bytes.AsSpan(builder.EntriesOffset, BundleEntry.NameFieldSize).Fill((byte)('A' ^ 0xAA));

        Assert.Contains("terminator", ReadFails(bytes).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_name_is_rejected()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        bytes[builder.EntriesOffset] = 0xAA;

        ReadFails(bytes);
    }

    [Fact]
    public void Entry_the_engine_cannot_find_is_rejected()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        int tableOffset = BundleBuilder.HeaderOffset + BundleArchive.HeaderSize;
        for (int slot = 0; slot < builder.SlotCount; slot++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(tableOffset + (2 * slot)), 4);
        }

        Assert.Contains("would not find", ReadFails(bytes).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Hash_table_with_earlier_start_is_kept_as_stored()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        int tableOffset = BundleBuilder.HeaderOffset + BundleArchive.HeaderSize;
        for (int slot = 0; slot < builder.SlotCount; slot++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(tableOffset + (2 * slot)), 0);
        }

        BundleArchive bundle = BundleArchive.Read(bytes, "test");

        Assert.All(bundle.HashTable, value => Assert.Equal(0, value));
        Assert.NotEqual(bundle.BuildHashTable(), bundle.HashTable);
    }

    [Theory]
    [InlineData(1000, 1)]
    [InlineData(0, 1000)]
    [InlineData(-8, 1)]
    [InlineData(0, -1)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void Entry_outside_the_data_is_rejected(int offset, int length)
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        WriteInt32(bytes, builder.EntriesOffset + 0xCC, offset);
        WriteInt32(bytes, builder.EntriesOffset + 0xC8, length);

        ReadFails(bytes);
    }
}
