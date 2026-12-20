using System.Text;
using OpenSquadron.Core.Formats.Tab;
using OpenSquadron.Core.Text;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Tests.Text;

public class LngmTranslationTests
{
    private const string Installed =
        "LANGID\tde\nLEVEL_ONE\tHinterhalt\\nim Morgengrauen\nUNUSED\tnicht in TXT\nOTHER_KEY\ta\n" +
        "BRIEF\tFliegt\n\x1A";

    private static TabFile Lngm(string text = Installed) =>
        TabFile.Read(Encoding.Latin1.GetBytes(text), TabDialect.Config, "LNGM.DAT");

    private static PoCatalog Export(TabFile? lngm) =>
        PoCatalog.Read(LngmTranslation.Export(TxtSample.Resources(), lngm).Write(), "lngm.po");

    private static PoEntry Entry(PoCatalog catalog, string key) => catalog.Entries.Single(e => e.Context == key);

    private static (TabFile File, TextImportReport Report) Import(PoCatalog catalog, TabFile? baseFile) =>
        LngmTranslation.Import(catalog, TxtSample.Resources(), baseFile, "lngm.po");

    [Fact]
    public void Export_gives_one_message_per_key_with_the_installed_value()
    {
        PoCatalog catalog = Export(Lngm());

        Assert.Equal("de", catalog.GetHeader("Language"));
        Assert.Equal("lngm", catalog.GetHeader("X-Osq-Kind"));
        Assert.Equal(["LEVEL_ONE", "PRESS_BUTTON", "BRIEF", "PILOT01"], catalog.Entries.Select(e => e.Context));
        PoEntry first = Entry(catalog, "LEVEL_ONE");
        Assert.Equal("Ambush at dawn", first.Id);
        Assert.Equal("Hinterhalt\nim Morgengrauen", first.Translation);
        Assert.Equal(["front_TXT#0", "game_TXT#0"], first.References);
        Assert.Empty(first.ExtractedComments);
        Assert.Equal("", Entry(catalog, "PRESS_BUTTON").Translation);
        PoEntry brief = Entry(catalog, "BRIEF");
        Assert.Equal("Fly to the base.", brief.Id);
        Assert.Equal(["voice_TXT#1 has another English text: Another briefing"], brief.ExtractedComments);
    }

    [Fact]
    public void Export_without_lngm_is_a_template()
    {
        PoCatalog catalog = Export(null);

        Assert.Equal("", catalog.GetHeader("Language"));
        Assert.All(catalog.Entries, e => Assert.Equal("", e.Translation));
    }

    [Fact]
    public void Import_of_an_unchanged_export_gives_the_same_bytes()
    {
        TabFile lngm = Lngm();
        byte[] bytes = lngm.Write();

        (TabFile file, TextImportReport report) = Import(Export(lngm), lngm);

        Assert.Equal(new TextImportReport(0, 2, 2, 0), report);
        Assert.Equal(bytes, file.Write());
    }

    [Fact]
    public void Import_rewrites_changed_keys_and_adds_new_ones()
    {
        PoCatalog catalog = Export(Lngm());
        Entry(catalog, "BRIEF").Translation = "Fliegt zur Basis.";
        Entry(catalog, "PILOT01").Translation = "Bleib\tauf Kurs";

        (TabFile file, TextImportReport report) = Import(catalog, Lngm());

        Assert.Equal(2, report.Changed);
        Assert.Equal(
            Encoding.Latin1.GetBytes(
                "LANGID\tde\nLEVEL_ONE\tHinterhalt\\nim Morgengrauen\nUNUSED\tnicht in TXT\nOTHER_KEY\ta\n" +
                "BRIEF\tFliegt zur Basis.\nPILOT01\tBleib\\tauf Kurs\n\x1A"),
            file.Write());
    }

    [Fact]
    public void Import_without_lngm_creates_one_with_the_languages_langid()
    {
        PoCatalog catalog = Export(null);
        catalog.Header[catalog.Header.FindIndex(f => f.Key == "Language")] = new("Language", "es");
        Entry(catalog, "PILOT01").Translation = "Mant\u00E9n el rumbo";

        (TabFile file, _) = Import(catalog, null);

        Assert.Equal(Encoding.Latin1.GetBytes("LANGID\tsp\r\nPILOT01\tMant\u00E9n el rumbo\r\n"), file.Write());
    }

    [Fact]
    public void New_language_without_a_langid_gets_only_its_texts()
    {
        PoCatalog catalog = Export(null);
        catalog.Header[catalog.Header.FindIndex(f => f.Key == "Language")] = new("Language", "pl");
        Entry(catalog, "PILOT01").Translation = "Trzymaj kurs";

        (TabFile file, _) = Import(catalog, null);

        Assert.Equal(Encoding.Latin1.GetBytes("PILOT01\tTrzymaj kurs\r\n"), file.Write());
    }

    [Fact]
    public void Import_without_lngm_and_without_translations_is_rejected() =>
        Assert.Throws<InvalidDataException>(() => Import(Export(null), null));

    [Fact]
    public void Unknown_key_stale_source_and_bad_character_are_listed()
    {
        PoCatalog catalog = Export(Lngm());
        catalog.Entries.Add(new PoEntry { Context = "UNUSED", Id = "x", Translation = "y" });
        Entry(catalog, "PILOT01").Id = "Hold your course!";
        Entry(catalog, "PRESS_BUTTON").Translation = "NACIŚNIJ \u0001";
        TabFile lngm = Lngm();
        byte[] bytes = lngm.Write();

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => Import(catalog, lngm));

        Assert.Contains("3 problem(s)", error.Message, StringComparison.Ordinal);
        Assert.Contains("UNUSED: not a key", error.Message, StringComparison.Ordinal);
        Assert.Contains("PILOT01: the English text differs", error.Message, StringComparison.Ordinal);
        Assert.Contains("PRESS_BUTTON: 'Ś'", error.Message, StringComparison.Ordinal);
        Assert.Equal(bytes, lngm.Write());
    }

    [Fact]
    public void Txt_file_is_rejected()
    {
        PoCatalog catalog = TxtTranslation.Export(TxtSample.Resources(), TextLanguage.All[1]);

        Assert.Throws<InvalidDataException>(() => Import(catalog, Lngm()));
    }
}
