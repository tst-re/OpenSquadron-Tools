using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Tests.Text.Po;

public class PoCatalogTests
{
    private static PoCatalog Read(string text) => PoCatalog.Read(text, "test.po");

    [Fact]
    public void Written_catalog_reads_back_the_same()
    {
        var catalog = new PoCatalog();
        catalog.Header.Add(new("Language", "de"));
        catalog.Header.Add(new("X-Osq-Kind", "txt"));
        var entry = new PoEntry
        {
            Context = "front_TXT#52",
            Id = "PRESS \u0001 TO \"START\"\tNOW\\",
            Translation = "Zwei\nZeilen\n",
        };
        entry.ExtractedComments.Add("key: PRESS_BUTTON");
        entry.ExtractedComments.Add("line\nbreak");
        entry.References.Add("front_TXT#52");
        entry.Flags.Add("fuzzy");
        entry.TranslatorComments.Add("checked");
        catalog.Entries.Add(entry);

        PoCatalog again = Read(catalog.Write());

        Assert.Equal(catalog.Header, again.Header);
        PoEntry read = Assert.Single(again.Entries);
        Assert.Equal(entry.Context, read.Context);
        Assert.Equal(entry.Id, read.Id);
        Assert.Equal(entry.Translation, read.Translation);
        Assert.Equal(["key: PRESS_BUTTON", @"line\nbreak"], read.ExtractedComments);
        Assert.Equal(entry.References, read.References);
        Assert.Equal(["checked"], read.TranslatorComments);
        Assert.True(read.IsFuzzy);
    }

    [Fact]
    public void Multi_line_string_is_written_one_line_per_line_end()
    {
        var catalog = new PoCatalog();
        catalog.Entries.Add(new PoEntry { Id = "one\ntwo", Translation = "x" });

        Assert.Contains("msgid \"\"\n\"one\\n\"\n\"two\"\n", catalog.Write(), StringComparison.Ordinal);
    }

    [Fact]
    public void Gettext_escapes_and_continued_strings_are_read()
    {
        PoCatalog catalog = Read(
            "\uFEFFmsgid \"\"\nmsgstr \"Language: fr\\n\"\n\n" +
            "msgctxt \"K\"\nmsgid \"a\\x41\\101\\a\\'\\?\"\nmsgstr \"\"\n  \"x\"   \n\"y\"\r\n");

        Assert.Equal("fr", catalog.GetHeader("language"));
        PoEntry entry = Assert.Single(catalog.Entries);
        Assert.Equal("aAA\a'?", entry.Id);
        Assert.Equal("xy", entry.Translation);
    }

    [Fact]
    public void Obsolete_and_previous_messages_are_skipped()
    {
        PoCatalog catalog = Read(
            "#| msgid \"old\"\nmsgid \"a\"\nmsgstr \"b\"\n\n#~ msgid \"gone\"\n#~ msgstr \"weg\"\n");

        Assert.Equal("a", Assert.Single(catalog.Entries).Id);
    }

    [Fact]
    public void Message_without_context_and_empty_id_after_the_first_is_a_message()
    {
        PoCatalog catalog = Read("msgid \"a\"\nmsgstr \"b\"\n\nmsgid \"\"\nmsgstr \"c\"\n");

        Assert.Empty(catalog.Header);
        Assert.Equal(2, catalog.Entries.Count);
    }

    [Theory]
    [InlineData("msgstr \"b\"\n")]
    [InlineData("msgid \"a\"\n")]
    [InlineData("msgid \"a\"\nmsgid \"b\"\nmsgstr \"c\"\n")]
    [InlineData("msgid \"a\"\nmsgstr \"b\"\nmsgstr \"c\"\n")]
    [InlineData("\"loose\"\n")]
    [InlineData("msgid \"a\\q\"\nmsgstr \"\"\n")]
    [InlineData("msgid \"a\\x\"\nmsgstr \"\"\n")]
    [InlineData("msgid \"a\nmsgstr \"\"\n")]
    [InlineData("msgid \"a\"b\"\nmsgstr \"\"\n")]
    [InlineData("msgid \"a\\\"\nmsgstr \"\"\n")]
    [InlineData("msgid \"a\"\nmsgid_plural \"as\"\nmsgstr[0] \"\"\n")]
    [InlineData("msgid \"a\"\nmsgtxt \"b\"\n")]
    [InlineData("msgid \"a\"\nmsgctxt \"c\"\nmsgstr \"b\"\n")]
    public void Malformed_file_is_rejected_with_its_line(string text)
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => Read(text));

        Assert.StartsWith("test.po:", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Plural_forms_are_named_in_the_error()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => Read("msgid \"a\"\nmsgid_plural \"as\"\nmsgstr[0] \"\"\n"));

        Assert.Contains("plural", error.Message, StringComparison.Ordinal);
    }
}
