using System.Globalization;
using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Formats.Tab;
using OpenSquadron.Core.Formats.Txt;
using OpenSquadron.Core.Text;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Tests.Text;

/// <summary>
/// Data level: the TXT tables of the player's <c>DATA.DAT</c> and, when installed, <c>LNGM.DAT</c>
/// (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class TextTranslationDataTests
{
    private static (byte[] Hdr, byte[] Dat) LoadArchive()
    {
        string data = GameData.GetPath("DATA", "OUT");
        return (File.ReadAllBytes(Path.Combine(data, "DATA.HDR")), File.ReadAllBytes(Path.Combine(data, "DATA.DAT")));
    }

    [Fact]
    public void Every_table_reads_and_writes_back_byte_for_byte()
    {
        (byte[] hdr, byte[] dat) = LoadArchive();
        List<DatPackage> packages = DatArchive.Read(hdr, dat);

        foreach (TxtResource resource in TxtResource.ReadAll(packages))
        {
            Assert.Equal(TextLanguage.All.Count, resource.Table.Blocks.Count);
            Assert.True(resource.Table.StringCount > 0);
            byte[] stored = packages.Single(p => p.Name == TxtResource.PackageName)
                .Entries.Single(e => e.Name == resource.Name).Data!;
            Assert.True(
                stored.AsSpan().SequenceEqual(resource.Table.Write()), $"{resource.Name} differs after writing.");
        }
    }

    [Fact]
    public void Export_and_import_of_every_language_gives_the_players_archive_byte_for_byte()
    {
        (byte[] hdr, byte[] dat) = LoadArchive();

        foreach (TextLanguage language in TextLanguage.All)
        {
            List<DatPackage> packages = DatArchive.Read(hdr, dat);
            List<TxtResource> resources = TxtResource.ReadAll(packages);
            string po = TxtTranslation.Export(resources, language).Write();

            TextImportReport report = TxtTranslation.Import(PoCatalog.Read(po, "export.po"), resources, "export.po");
            TxtResource.WriteAll(packages, resources);
            (byte[] hdr2, byte[] dat2) = DatArchive.Write(packages);

            Assert.Equal(0, report.Changed);
            Assert.True(hdr.AsSpan().SequenceEqual(hdr2), $"DATA.HDR differs after importing {language.Code}.");
            Assert.True(dat.AsSpan().SequenceEqual(dat2), $"DATA.DAT differs after importing {language.Code}.");
        }
    }

    [Fact]
    public void Changed_string_is_read_back_from_the_written_archive()
    {
        (byte[] hdr, byte[] dat) = LoadArchive();
        List<DatPackage> packages = DatArchive.Read(hdr, dat);
        List<TxtResource> resources = TxtResource.ReadAll(packages);
        PoCatalog catalog = PoCatalog.Read(TxtTranslation.Export(resources, TextLanguage.All[1]).Write(), "de.po");
        PoEntry first = catalog.Entries.First(e => e.Context!.StartsWith("voice_TXT#", StringComparison.Ordinal));
        first.Translation += " (geändert)";

        TxtTranslation.Import(catalog, resources, "de.po");
        TxtResource.WriteAll(packages, resources);
        (byte[] hdr2, byte[] dat2) = DatArchive.Write(packages);
        List<TxtResource> again = TxtResource.ReadAll(DatArchive.Read(hdr2, dat2));

        TextTable voice = again.Single(r => r.Name == "voice_TXT").Table;
        int index = int.Parse(first.Context!["voice_TXT#".Length..], CultureInfo.InvariantCulture);
        Assert.Equal(first.Translation, Windows1252.Decode(voice.Blocks[1][index].Text));
    }

    [Fact]
    public void Installed_lngm_exports_and_imports_back_byte_for_byte()
    {
        string? path = Directory.EnumerateFiles(GameData.Folder)
            .FirstOrDefault(f => string.Equals(Path.GetFileName(f), "LNGM.DAT", StringComparison.OrdinalIgnoreCase));
        if (path is null)
        {
            Assert.Skip("The game folder has no LNGM.DAT (English release).");
        }

        byte[] bytes = File.ReadAllBytes(path);
        (byte[] hdr, byte[] dat) = LoadArchive();
        List<TxtResource> resources = TxtResource.ReadAll(DatArchive.Read(hdr, dat));
        TabFile lngm = TabFile.Read(bytes, TabDialect.Config, "LNGM.DAT");
        string po = LngmTranslation.Export(resources, lngm).Write();

        (TabFile file, TextImportReport report) =
            LngmTranslation.Import(PoCatalog.Read(po, "lngm.po"), resources, lngm, "lngm.po");

        Assert.Equal(0, report.Changed);
        Assert.True(bytes.AsSpan().SequenceEqual(file.Write()), "LNGM.DAT differs after export and import.");
    }
}
