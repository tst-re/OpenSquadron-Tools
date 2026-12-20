using OpenSquadron.Core.Formats.Txt;
using OpenSquadron.Core.Text;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Tests.Text;

public class TxtTranslationTests
{
    private static TextLanguage German => TextLanguage.FromCode("de")!;

    private static PoCatalog Export(TextLanguage language) =>
        PoCatalog.Read(TxtTranslation.Export(TxtSample.Resources(), language).Write(), "export.po");

    private static PoEntry Entry(PoCatalog catalog, string context) =>
        catalog.Entries.Single(e => e.Context == context);

    private static string Text(List<TxtResource> resources, int table, int block, int index) =>
        Windows1252.Decode(resources[table].Table.Blocks[block][index].Text);

    private static InvalidDataException ImportFails(PoCatalog catalog) =>
        Assert.Throws<InvalidDataException>(() => TxtTranslation.Import(catalog, TxtSample.Resources(), "de.po"));

    [Fact]
    public void Export_gives_one_message_per_string_with_the_english_text_as_source()
    {
        PoCatalog catalog = Export(German);

        Assert.Equal("de", catalog.GetHeader("Language"));
        Assert.Equal("txt", catalog.GetHeader("X-Osq-Kind"));
        Assert.Equal(7, catalog.Entries.Count);
        PoEntry first = Entry(catalog, "front_TXT#0");
        Assert.Equal("Ambush at dawn", first.Id);
        Assert.Equal("Hinterhalt", first.Translation);
        Assert.Equal(["key: LEVEL_ONE"], first.ExtractedComments);
        Assert.Equal("PRESS \u0001 TO START", Entry(catalog, "front_TXT#1").Id);
        Assert.Equal("DRÜCKE \u0001", Entry(catalog, "front_TXT#1").Translation);
        Assert.Equal("no key", Entry(catalog, "front_TXT#2").Id);
        Assert.Contains(
            Entry(catalog, "voice_TXT#0").ExtractedComments, c => c.StartsWith("Subtitle", StringComparison.Ordinal));
    }

    [Fact]
    public void English_export_translates_each_text_to_itself()
    {
        PoCatalog catalog = Export(TextLanguage.All[0]);

        Assert.All(catalog.Entries, e => Assert.Equal(e.Id, e.Translation));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("fr")]
    [InlineData("it")]
    [InlineData("es")]
    public void Import_of_an_unchanged_export_gives_the_same_bytes(string code)
    {
        PoCatalog catalog = Export(TextLanguage.FromCode(code)!);
        List<TxtResource> resources = TxtSample.Resources();

        TextImportReport report = TxtTranslation.Import(catalog, resources, "export.po");

        Assert.Equal(new TextImportReport(0, 7, 0, 0), report);
        Assert.Equal(TxtSample.Front(), resources[0].Table.Write());
        Assert.Equal(TxtSample.Game(), resources[1].Table.Write());
        Assert.Equal(TxtSample.Voice(), resources[2].Table.Write());
    }

    [Fact]
    public void Import_changes_the_block_of_the_files_language_only()
    {
        PoCatalog catalog = Export(German);
        Entry(catalog, "game_TXT#1").Translation = "Fliegt zur Basis, schnell.";
        Entry(catalog, "voice_TXT#0").Translation = "Auf Kurs bleiben";
        List<TxtResource> resources = TxtSample.Resources();

        TextImportReport report = TxtTranslation.Import(catalog, resources, "de.po");

        Assert.Equal(2, report.Changed);
        List<TxtResource> again =
        [
            new("front_TXT", TextTable.Read(resources[0].Table.Write(), false, "front_TXT")),
            new("game_TXT", TextTable.Read(resources[1].Table.Write(), false, "game_TXT")),
            new("voice_TXT", TextTable.Read(resources[2].Table.Write(), true, "voice_TXT")),
        ];
        Assert.Equal("Fliegt zur Basis, schnell.", Text(again, 1, 1, 1));
        Assert.Equal("Auf Kurs bleiben", Text(again, 2, 1, 0));
        Assert.Equal("Volate alla base.", Text(again, 1, 3, 1));
        Assert.Equal(TxtSample.Front(), resources[0].Table.Write());
    }

    [Fact]
    public void English_import_keeps_the_key_and_replaces_the_default_text()
    {
        PoCatalog catalog = Export(TextLanguage.All[0]);
        Entry(catalog, "front_TXT#0").Translation = "Ambush at noon";
        Entry(catalog, "front_TXT#2").Translation = "still no key";
        List<TxtResource> resources = TxtSample.Resources();

        TxtTranslation.Import(catalog, resources, "en.po");

        Assert.Equal(@"\LEVEL_ONE\Ambush at noon", Text(resources, 0, 0, 0));
        Assert.Equal("still no key", Text(resources, 0, 0, 2));
    }

    [Fact]
    public void Empty_and_fuzzy_translations_leave_the_stored_text()
    {
        PoCatalog catalog = Export(German);
        Entry(catalog, "front_TXT#0").Translation = "";
        Entry(catalog, "front_TXT#2").Translation = "neu";
        Entry(catalog, "front_TXT#2").Flags.Add("fuzzy");
        List<TxtResource> resources = TxtSample.Resources();

        TextImportReport report = TxtTranslation.Import(catalog, resources, "de.po");

        Assert.Equal(new TextImportReport(0, 5, 1, 1), report);
        Assert.Equal("Hinterhalt", Text(resources, 0, 1, 0));
        Assert.Equal("ohne", Text(resources, 0, 1, 2));
    }

    [Fact]
    public void Every_problem_is_listed_and_nothing_changes()
    {
        PoCatalog catalog = Export(German);
        Entry(catalog, "front_TXT#0").Id = "Ambush at noon";
        Entry(catalog, "front_TXT#1").Translation = "zażółć";
        Entry(catalog, "front_TXT#2").Translation = @"\KEY\text";
        Entry(catalog, "game_TXT#0").Translation = "a\0b";
        Entry(catalog, "game_TXT#1").Translation = "Geändert";
        catalog.Entries.Add(new PoEntry { Context = "front_TXT#99", Id = "x", Translation = "y" });
        catalog.Entries.Add(new PoEntry { Context = "other_TXT#0", Id = "x", Translation = "y" });
        catalog.Entries.Add(new PoEntry { Context = "voice_TXT#1", Id = "Another briefing", Translation = "y" });
        List<TxtResource> resources = TxtSample.Resources();

        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => TxtTranslation.Import(catalog, resources, "de.po"));

        Assert.Contains("7 problem(s)", error.Message, StringComparison.Ordinal);
        Assert.Contains("front_TXT#0: the English text differs", error.Message, StringComparison.Ordinal);
        Assert.Contains("U+017C", error.Message, StringComparison.Ordinal);
        Assert.Contains("front_TXT#2: a text that starts with a backslash", error.Message, StringComparison.Ordinal);
        Assert.Contains("game_TXT#0: the text contains a NUL", error.Message, StringComparison.Ordinal);
        Assert.Contains("front_TXT#99: not a string", error.Message, StringComparison.Ordinal);
        Assert.Contains("other_TXT#0: not a string", error.Message, StringComparison.Ordinal);
        Assert.Contains("voice_TXT#1: listed twice", error.Message, StringComparison.Ordinal);
        Assert.Equal("Fliegt zur Basis.", Text(resources, 1, 1, 1));
    }

    [Fact]
    public void Language_without_a_block_points_to_lngm()
    {
        PoCatalog catalog = Export(German);
        catalog.Header[catalog.Header.FindIndex(f => f.Key == "Language")] = new("Language", "pl");

        InvalidDataException error = ImportFails(catalog);

        Assert.Contains("'pl' has no block", error.Message, StringComparison.Ordinal);
        Assert.Contains("lngm.dat", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void File_of_another_kind_is_rejected()
    {
        PoCatalog catalog = Export(German);
        catalog.Header[catalog.Header.FindIndex(f => f.Key == "X-Osq-Kind")] = new("X-Osq-Kind", "lngm");

        Assert.Contains("'lngm' translation file", ImportFails(catalog).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void File_without_a_kind_is_rejected()
    {
        PoCatalog catalog = Export(German);
        catalog.Header.RemoveAll(f => f.Key == "X-Osq-Kind");

        Assert.Contains("X-Osq-Kind", ImportFails(catalog).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void File_in_another_charset_is_rejected()
    {
        PoCatalog catalog = Export(German);
        catalog.Header[catalog.Header.FindIndex(f => f.Key == "Content-Type")] =
            new("Content-Type", "text/plain; charset=ISO-8859-1");

        Assert.Contains("UTF-8", ImportFails(catalog).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Too_long_subtitle_is_rejected_when_the_table_is_written()
    {
        PoCatalog catalog = Export(German);
        Entry(catalog, "voice_TXT#0").Translation = new string('A', TextTable.SayBufferSize);
        List<TxtResource> resources = TxtSample.Resources();
        TxtTranslation.Import(catalog, resources, "de.po");

        Assert.Throws<InvalidDataException>(resources[2].Table.Write);
    }

    [Fact]
    public void File_of_all_tables_imports_into_one_table_and_skips_the_others()
    {
        PoCatalog catalog = Export(German);
        Entry(catalog, "voice_TXT#1").Translation = "Ein anderes Briefing";
        List<TxtResource> voice = [TxtSample.Resources()[2]];

        TextImportReport report = TxtTranslation.Import(catalog, voice, "de.po");

        Assert.Equal(new TextImportReport(1, 1, 0, 0, 5), report);
        Assert.Equal("Ein anderes Briefing", Text(voice, 0, 1, 1));
    }

    [Fact]
    public void File_without_a_message_for_the_table_is_rejected()
    {
        PoCatalog catalog = Export(German);
        catalog.Entries.RemoveAll(e => e.Context!.StartsWith("voice_TXT#", StringComparison.Ordinal));

        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => TxtTranslation.Import(catalog, [TxtSample.Resources()[2]], "de.po"));

        Assert.Contains("no message for voice_TXT", error.Message, StringComparison.Ordinal);
    }
}
