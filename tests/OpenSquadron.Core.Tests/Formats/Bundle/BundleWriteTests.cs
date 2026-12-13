using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

public class BundleWriteTests
{
    private static BundleBuilder Sample(bool withData = true) => new BundleBuilder { WithData = withData }
        .Add(@"\DIR\FIRST.BIN", 1, 2, 3)
        .Add(@"\DIR\SUB\SECOND.TXT", 4, 5)
        .Add(@"\THIRD", 6)
        .Add(@"\DIR\EMPTY.DAT");

    private static BundleArchive Read(byte[] bytes) => BundleArchive.Read(bytes, "test");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Read_then_write_gives_the_same_bytes(bool withData)
    {
        byte[] bytes = Sample(withData).Build();

        Assert.Equal(bytes, Read(bytes).Write());
    }

    [Fact]
    public void Name_tail_reserved_fields_and_stored_hash_table_are_written_back()
    {
        BundleBuilder builder = Sample();
        byte[] bytes = builder.Build();
        bytes[builder.EntriesOffset + 120] = 0x55;
        bytes[builder.EntriesOffset + 0xD0 + 1] = 7;
        bytes[BundleBuilder.HeaderOffset + 0x02] = 9;
        bytes[BundleBuilder.HeaderOffset + 0x0F + 5] = 8;
        bytes[BundleBuilder.HeaderOffset + BundleArchive.HeaderSize] = 0; // slot 0 starts at entry 0, not stored as 4

        Assert.Equal(bytes, Read(bytes).Write());
    }

    [Fact]
    public void Changed_data_shifts_the_offsets_and_keeps_the_data_order()
    {
        BundleArchive bundle = Read(Sample().Build());
        BundleEntry first = bundle.Entries.Single(e => e.Name == @"\DIR\FIRST.BIN");
        List<string> dataOrder = [.. bundle.Entries.OrderBy(e => e.DataOffset).Select(e => e.Name)];
        first.Data = [.. Enumerable.Repeat((byte)0xEE, 100)];

        BundleArchive written = Read(bundle.Write());

        Assert.Equal(dataOrder, written.Entries.OrderBy(e => e.DataOffset).Select(e => e.Name));
        Assert.Equal(100, written.Entries.Single(e => e.Name == @"\DIR\FIRST.BIN").DataLength);
        Assert.Equal([6], written.Entries.Single(e => e.Name == @"\THIRD").Data);
        Assert.True(written.HasContiguousData());
    }

    [Fact]
    public void Added_entry_gets_a_hash_table_slot()
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.HashTable = [];
        bundle.Entries.Add(new BundleEntry { Name = @"\NEW\FILE", Data = [42] });

        BundleArchive written = Read(bundle.Write());

        Assert.Equal([42], written.Entries.Single(e => e.Name == @"\NEW\FILE").Data);
        Assert.Equal(written.BuildHashTable(), written.HashTable);
    }

    [Theory]
    [InlineData(@"\lower\case")]
    [InlineData("")]
    [InlineData("\\Ā")]
    public void Name_the_game_cannot_find_is_refused(string name)
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.HashTable = [];
        bundle.Entries[0].Name = name;

        Assert.Throws<InvalidDataException>(bundle.Write);
    }

    [Fact]
    public void Name_of_200_bytes_is_refused()
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.HashTable = [];
        bundle.Entries[0].Name = @"\" + new string('A', 199);

        Assert.Throws<InvalidDataException>(bundle.Write);
    }

    [Fact]
    public void Name_of_199_bytes_is_written()
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.HashTable = [];
        bundle.Entries[0].Name = @"\" + new string('A', 198);

        Assert.Equal(bundle.Entries[0].Name, Read(bundle.Write()).Entries[0].Name);
    }

    [Fact]
    public void Too_many_entries_are_refused()
    {
        var bundle = new BundleArchive { Kind = BundleKind.Data, SlotCount = 16 };
        for (int i = 0; i <= BundleArchive.MaxEntryCount; i++)
        {
            bundle.Entries.Add(new BundleEntry { Name = $@"\F{i}", Data = [] });
        }

        Assert.Throws<InvalidDataException>(bundle.Write);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [InlineData(0x20000)]
    public void Bad_slot_count_is_refused(int slotCount)
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.HashTable = [];
        bundle.SlotCount = slotCount;

        Assert.Throws<InvalidDataException>(bundle.Write);
    }

    [Fact]
    public void Stale_hash_table_is_refused()
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.Entries.Insert(0, new BundleEntry { Name = @"\NEW", Data = [] });

        Assert.Throws<InvalidDataException>(bundle.Write);
    }

    [Fact]
    public void Data_entry_without_data_is_refused()
    {
        BundleArchive bundle = Read(Sample().Build());
        bundle.Entries[1].Data = null;

        Assert.Throws<InvalidDataException>(bundle.Write);
    }
}
