using System.Buffers.Binary;
using System.Text;
using OpenSquadron.Core.Formats.Txt;

namespace OpenSquadron.Core.Tests.Formats.Txt;

public class TextTableTests
{
    private static TxtBuilder Strings() => new TxtBuilder { Leftover = [(byte)'T', (byte)'_'], UnusedOffset = 7 }
        .Add(@"\FIRST\Hello", @"\SECOND\Hi!", "plain")
        .Add("Hallo", "Hi!", "glatt");

    private static TxtBuilder Say() => new TxtBuilder { IsSay = true, SayPad = 0xC3, Leftover = [0x11, 0x22, 0x33] }
        .Add(@"\PILOT01\Hold the course", @"\PILOT02\Copy")
        .Add("Kurs halten", "Verstanden");

    private static string Text(TextTable table, int block, int index) =>
        Encoding.Latin1.GetString(table.Blocks[block][index].Text);

    private static T ReadFails<T>(byte[] bytes, bool isSay = false)
        where T : Exception =>
        Assert.Throws<T>(() => TextTable.Read(bytes, isSay, "test_TXT"));

    [Fact]
    public void String_table_is_decrypted_with_pads_and_leftover_bytes()
    {
        TextTable table = TextTable.Read(Strings().Build(), isSay: false, "test_TXT");

        Assert.False(table.IsSay);
        Assert.Equal(3, table.StringCount);
        Assert.Equal(2, table.Blocks.Count);
        Assert.Equal(@"\FIRST\Hello", Text(table, 0, 0));
        Assert.Equal("glatt", Text(table, 1, 2));
        Assert.Equal("*"u8.ToArray(), table.Blocks[0][0].Tail);
        Assert.Empty(table.Blocks[0][1].Tail);
        Assert.Equal("T_"u8.ToArray(), table.Blocks[0][2].Tail);
        Assert.Equal([7, 7, 7], table.UnusedOffsets);
    }

    [Fact]
    public void Say_table_is_decrypted_entry_by_entry()
    {
        TextTable table = TextTable.Read(Say().Build(), isSay: true, "voice_TXT");

        Assert.True(table.IsSay);
        Assert.Equal(@"\PILOT01\Hold the course", Text(table, 0, 0));
        Assert.Equal("Verstanden", Text(table, 1, 1));
        Assert.Equal(new byte[] { 0xC3 }, table.Blocks[0][0].Tail);
        Assert.Equal(new byte[] { 0xC3, 0x11, 0x22, 0x33 }, table.Blocks[1][1].Tail);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Write_gives_back_the_bytes_that_were_read(bool isSay)
    {
        byte[] bytes = (isSay ? Say() : Strings()).Build();

        Assert.Equal(bytes, TextTable.Read(bytes, isSay, "test_TXT").Write());
    }

    [Fact]
    public void Set_text_with_the_stored_text_keeps_every_byte()
    {
        byte[] bytes = Strings().Build();
        TextTable table = TextTable.Read(bytes, isSay: false, "test_TXT");

        Assert.False(table.SetText(0, 2, "plain"u8.ToArray()));
        Assert.Equal(bytes, table.Write());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Changed_string_is_stored_and_the_others_keep_their_text(bool isSay)
    {
        TextTable table = TextTable.Read((isSay ? Say() : Strings()).Build(), isSay, "test_TXT");

        Assert.True(table.SetText(1, 0, "Ein viel laengerer Text"u8.ToArray()));
        TextTable again = TextTable.Read(table.Write(), isSay, "test_TXT");

        Assert.Equal("Ein viel laengerer Text", Text(again, 1, 0));
        Assert.Equal(Text(table, 0, 0), Text(again, 0, 0));
        Assert.Equal(Text(table, 0, 1), Text(again, 0, 1));
        Assert.Equal(Text(table, 1, 1), Text(again, 1, 1));
    }

    [Fact]
    public void Changed_string_gets_the_pad_of_the_original_files()
    {
        TextTable table = TextTable.Read(Strings().Build(), isSay: false, "test_TXT");

        table.SetText(0, 1, "four"u8.ToArray());
        table.SetText(0, 2, "six"u8.ToArray());

        Assert.Equal("*"u8.ToArray(), table.Blocks[0][1].Tail);
        Assert.Empty(table.Blocks[0][2].Tail);
        Assert.All(table.Blocks[0], s => Assert.Equal(0, s.StoredLength % 2));
    }

    [Fact]
    public void Truncated_header_is_rejected() =>
        ReadFails<InvalidDataException>(Strings().Build()[..20]);

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Language_count_out_of_range_is_rejected(int count)
    {
        byte[] bytes = Strings().Build();
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)count);

        ReadFails<InvalidDataException>(bytes);
    }

    [Fact]
    public void Block_offset_past_the_end_is_rejected()
    {
        byte[] bytes = Strings().Build();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), bytes.Length + 1);

        ReadFails<InvalidDataException>(bytes);
    }

    [Fact]
    public void Blocks_out_of_order_are_rejected()
    {
        byte[] bytes = Strings().Build();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), 20);

        ReadFails<InvalidDataException>(bytes);
    }

    [Fact]
    public void Block_too_small_for_its_offset_table_is_rejected()
    {
        byte[] bytes = new TxtBuilder().Add("A", "B").Build();
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(2), 1000);

        ReadFails<InvalidDataException>(bytes);
    }

    [Fact]
    public void String_offset_outside_its_block_is_rejected()
    {
        byte[] bytes = Strings().Build();
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(28 + 2), 0xFFF0);

        ReadFails<InvalidDataException>(bytes);
    }

    [Fact]
    public void String_without_a_nul_is_rejected()
    {
        byte[] bytes = new TxtBuilder().Add("AB").Build();
        bytes[^2] ^= 0x01;
        bytes[^1] ^= 0x01;

        ReadFails<InvalidDataException>(bytes);
    }

    [Fact]
    public void Gap_after_the_header_is_not_supported()
    {
        byte[] bytes = [.. Strings().Build(), 0];
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 29);
        for (int slot = 1; slot <= 2; slot++)
        {
            int value = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4 + (4 * slot)));
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4 + (4 * slot)), value + 1);
        }

        ReadFails<NotSupportedException>(bytes);
    }

    [Fact]
    public void Bytes_after_the_last_block_are_not_supported() =>
        ReadFails<NotSupportedException>([.. Strings().Build(), 0]);

    [Fact]
    public void Strings_out_of_order_are_not_supported()
    {
        byte[] bytes = new TxtBuilder().Add("AB", "CD").Build();
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(28 + 2), 4);

        ReadFails<NotSupportedException>(bytes);
    }

    [Fact]
    public void Say_entry_longer_than_the_games_buffer_is_not_written()
    {
        TextTable table = TextTable.Read(Say().Build(), isSay: true, "voice_TXT");
        table.SetText(0, 0, new byte[TextTable.SayBufferSize]);
        Array.Fill(table.Blocks[0][0].Text, (byte)'A');

        Assert.Throws<InvalidDataException>(table.Write);
    }

    [Fact]
    public void String_with_a_nul_is_not_written()
    {
        TextTable table = TextTable.Read(Strings().Build(), isSay: false, "test_TXT");
        table.SetText(0, 0, [(byte)'A', 0, (byte)'B']);

        Assert.Throws<InvalidDataException>(table.Write);
    }

    [Fact]
    public void Block_whose_string_would_start_past_65535_is_not_written()
    {
        TextTable table = TextTable.Read(Strings().Build(), isSay: false, "test_TXT");
        table.SetText(0, 0, Enumerable.Repeat((byte)'A', 70000).ToArray());

        Assert.Throws<InvalidDataException>(table.Write);
    }
}
