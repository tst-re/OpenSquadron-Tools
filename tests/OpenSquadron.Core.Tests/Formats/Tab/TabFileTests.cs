using System.Text;
using OpenSquadron.Core.Formats.Tab;

namespace OpenSquadron.Core.Tests.Formats.Tab;

public class TabFileTests
{
    private static byte[] Bytes(string text) => Encoding.Latin1.GetBytes(text);

    private static TabFile Config(string text) => TabFile.Read(Bytes(text), TabDialect.Config, "lngm.dat");

    private static string Value(TabFile file, string key) => Encoding.Latin1.GetString(file.Find(key)!);

    private static byte[] Encrypt(string text)
    {
        byte[] bytes = Bytes(text);
        return [.. "RCNE"u8, .. bytes.Select(b => (byte)(b ^ 0xDD))];
    }

    [Fact]
    public void Plain_file_gives_its_entries_with_upper_case_keys()
    {
        TabFile file = Config("LANGID\tde\r\nlevel_one\tHinterhalt\r\nEMPTY\r\n");

        Assert.False(file.Encrypted);
        Assert.Equal(
            ["LANGID", "LEVEL_ONE", "EMPTY"],
            file.Entries().Select(e => e.Key));
        Assert.Equal("Hinterhalt", Value(file, "Level_One"));
        Assert.Equal("", Value(file, "EMPTY"));
        Assert.Null(file.Find("MISSING"));
    }

    [Theory]
    [InlineData("A\t1\r\nB\t2\r\n")]
    [InlineData("A\t1\nB\t2\n")]
    [InlineData("A\t1\r\nB\t2\r\n\x1A")]
    [InlineData("A\t1\r\nB\t2")]
    [InlineData("")]
    public void Write_gives_back_the_bytes_that_were_read(string text)
    {
        byte[] bytes = Bytes(text);

        Assert.Equal(bytes, TabFile.Read(bytes, TabDialect.Config, "lngm.dat").Write());
    }

    [Fact]
    public void Byte_after_the_last_line_end_is_not_a_line()
    {
        TabFile file = Config("A\t1\r\n\x1A");

        Assert.Single(file.Lines);
        Assert.Equal([0x1A], file.Tail);
    }

    [Fact]
    public void Encrypted_file_is_decrypted_and_written_back_encrypted()
    {
        byte[] bytes = Encrypt("KEY\tWert\r\n");

        TabFile file = TabFile.Read(bytes, TabDialect.Config, "lngm.dat");

        Assert.True(file.Encrypted);
        Assert.Equal("Wert", Value(file, "KEY"));
        Assert.Equal(bytes, file.Write());
    }

    [Fact]
    public void Short_file_without_the_signature_is_plain_text()
    {
        TabFile file = Config("RC");

        Assert.False(file.Encrypted);
        Assert.Equal(Bytes("RC"), file.Write());
    }

    [Fact]
    public void Nul_byte_in_the_text_is_rejected() =>
        Assert.Throws<InvalidDataException>(() => Config("A\t1\0\r\n"));

    [Theory]
    [InlineData(@"a\nb", "a\nb")]
    [InlineData(@"a\tb\\c", "a\tb\\c")]
    [InlineData(@"\x41\x4z", "A\u0004z")]
    [InlineData(@"\xZ", "xZ")]
    [InlineData(@"\101\1ab", "A\u00FA")]
    [InlineData(@"\q\""", "q\"")]
    [InlineData(@"end\", "end")]
    public void Unescape_follows_the_engine(string stored, string decoded) =>
        Assert.Equal(Bytes(decoded), TabFile.Unescape(Bytes(stored)));

    [Fact]
    public void Escaped_tab_ends_the_key_because_the_escapes_are_decoded_first()
    {
        TabFile file = Config("KEY\\tA\tB\r\n");

        Assert.Equal("A\tB", Value(file, "KEY"));
    }

    [Fact]
    public void Set_value_with_the_stored_value_changes_nothing()
    {
        byte[] bytes = Bytes("key\tline\\none\r\nB\t2\n");
        TabFile file = TabFile.Read(bytes, TabDialect.Config, "lngm.dat");

        Assert.False(file.SetValue("KEY", Bytes("line\none")));
        Assert.Equal(bytes, file.Write());
    }

    [Fact]
    public void Set_value_rewrites_only_the_line_of_its_key()
    {
        TabFile file = Config("key\told\r\nB\t2\n\x1A");

        Assert.True(file.SetValue("KEY", Bytes("new\\text\nwith\ttab\u0001")));

        Assert.Equal(Bytes("key\tnew\\\\text\\nwith\\ttab\\x01\r\nB\t2\n\x1A"), file.Write());
        Assert.Equal("new\\text\nwith\ttab\u0001", Value(file, "KEY"));
    }

    [Fact]
    public void New_key_is_added_with_the_files_line_end()
    {
        TabFile file = Config("A\t1\nB\t2");

        Assert.True(file.SetValue("C", Bytes("3")));

        Assert.Equal(Bytes("A\t1\nB\t2\nC\t3\n"), file.Write());
    }

    [Fact]
    public void New_file_uses_crlf()
    {
        var file = new TabFile(TabDialect.Config);

        file.SetValue("LANGID", Bytes("de"));

        Assert.Equal(Bytes("LANGID\tde\r\n"), file.Write());
    }

    [Theory]
    [InlineData("")]
    [InlineData("TWO WORDS")]
    [InlineData(@"BACK\SLASH")]
    [InlineData("TAB\tKEY")]
    public void Key_that_cannot_be_stored_is_refused(string key) =>
        Assert.Throws<ArgumentException>(() => new TabFile(TabDialect.Config).SetValue(key, Bytes("x")));

    [Fact]
    public void Polyglot_value_turns_vt_into_lf_and_back()
    {
        TabFile file = TabFile.Read(Bytes("0001AUDIO\tzwei\vZeilen\r\n"), TabDialect.Polyglot, "language.tab");

        Assert.Equal("zwei\nZeilen", Value(file, "0001audio"));
        Assert.True(file.SetValue("0001AUDIO", Bytes("drei\nZeilen")));
        Assert.Equal(Bytes("0001AUDIO\tdrei\vZeilen\r\n"), file.Write());
    }

    [Fact]
    public void Polyglot_value_has_no_escapes()
    {
        TabFile file = TabFile.Read(Bytes("KEY\ta\\nb\r\n"), TabDialect.Polyglot, "language.tab");

        Assert.Equal("a\\nb", Value(file, "KEY"));
    }

    [Fact]
    public void Polyglot_value_cannot_hold_a_carriage_return() =>
        Assert.Throws<ArgumentException>(() => new TabFile(TabDialect.Polyglot).SetValue("KEY", Bytes("a\rb")));
}
