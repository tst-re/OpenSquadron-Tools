using System.CommandLine;
using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Formats.Tab;
using OpenSquadron.Core.Text;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq text</c>: export the game's texts to translation files and import them back.
/// </summary>
internal static class TextCommand
{
    private const string SourceHelp =
        "The game folder, a folder unpacked by osq dat unpack, one TXT table (front_TXT, game_TXT, voice_TXT) " +
        "or LNGM.DAT.";

    /// <summary>
    /// Creates the <c>text</c> command group.
    /// </summary>
    /// <param name="output">Receives the commands' normal output.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output)
    {
        var exportSource = new Argument<string>("source") { Description = SourceHelp };
        var exportOutput = new Argument<string>("out-folder") { Description = "Empty or missing output folder." };
        Option<string> exportTexts = TextsOption();
        Option<bool> exportSay = SayOption();
        var export = new Command("export", "Write the texts of <source> as gettext PO files to <out-folder>.")
        {
            exportSource,
            exportOutput,
            exportTexts,
            exportSay,
        };
        export.SetAction(result => Export(
            TextSource.Open(
                result.GetRequiredValue(exportSource), result.GetValue(exportTexts), result.GetValue(exportSay)),
            result.GetRequiredValue(exportOutput),
            output));

        var importFile = new Argument<string>("po-file") { Description = "A PO file written by osq text export." };
        var importSource = new Argument<string>("source") { Description = SourceHelp };
        var importOutput = new Argument<string>("out")
        {
            Description = "For a folder source, the folder that receives the changed files; for a file source, " +
                "the file to write (it may be the source itself). Never the game folder or its DATA\\OUT.",
        };
        Option<string> importTexts = TextsOption();
        Option<bool> importSay = SayOption();
        var import = new Command("import", "Import a PO file into the texts of <source> and write them to <out>.")
        {
            importFile,
            importSource,
            importOutput,
            importTexts,
            importSay,
        };
        import.SetAction(result => Import(
            result.GetRequiredValue(importFile),
            TextSource.Open(
                result.GetRequiredValue(importSource), result.GetValue(importTexts), result.GetValue(importSay)),
            result.GetRequiredValue(importOutput),
            output));

        return new Command("text", "Export the game's texts for translation and import them back.")
        {
            export,
            import,
        };
    }

    private static Option<string> TextsOption() => new("--texts")
    {
        Description = "For LNGM.DAT: the game folder or an unpacked folder, whose TXT tables give the English texts.",
    };

    private static Option<bool> SayOption() => new("--say")
    {
        Description = "For a TXT table with another name: read it as a SAY table (each string encrypted on its own).",
    };

    private static int Export(TextSource source, string outFolder, TextWriter output)
    {
        if (Directory.Exists(outFolder) && Directory.EnumerateFileSystemEntries(outFolder).Any())
        {
            throw new IOException($"Output folder '{outFolder}' is not empty.");
        }

        var files = new List<(string Name, PoCatalog Catalog)>();
        if (source.Kind != TextSourceKind.LngmFile)
        {
            int blocks = source.Resources.Min(r => r.Table.Blocks.Count);
            foreach (TextLanguage language in TextLanguage.All.Where(l => l.Block < blocks))
            {
                files.Add(($"txt-{language.Code}.po", TxtTranslation.Export(source.Resources, language)));
            }
        }

        if (source.Kind != TextSourceKind.TxtFile)
        {
            files.Add(("lngm.po", LngmTranslation.Export(source.Resources, source.Lngm)));
        }

        Directory.CreateDirectory(outFolder);
        foreach ((string name, PoCatalog catalog) in files)
        {
            File.WriteAllText(Path.Combine(outFolder, name), catalog.Write());
            output.WriteLine($"{name,-12} {catalog.Entries.Count,5} messages");
        }

        output.WriteLine(source.Kind != TextSourceKind.TxtFile && source.Lngm is null
            ? $"Exported to {outFolder}; there is no {TextSource.LngmName}, so lngm.po is a template."
            : $"Exported to {outFolder}.");
        return Program.ExitSuccess;
    }

    private static int Import(string poFile, TextSource source, string outPath, TextWriter output)
    {
        bool fileSource = source.Kind is TextSourceKind.TxtFile or TextSourceKind.LngmFile;
        string outFolder = fileSource ? Path.GetDirectoryName(Path.GetFullPath(outPath))! : outPath;
        if (TextSource.IsGameFolder(outFolder))
        {
            throw new IOException($"'{outPath}' is in a folder of the game; choose another one.");
        }

        string name = Path.GetFileName(poFile);
        PoCatalog catalog = PoCatalog.Read(File.ReadAllText(poFile), name);
        string kind = catalog.GetHeader("X-Osq-Kind") ?? "";
        TextImportReport report = kind == LngmTranslation.Kind
            ? ImportLngm(catalog, name, source, outPath, output)
            : ImportTxt(catalog, name, source, outPath, output);

        output.WriteLine(
            $"{report.Changed} changed, {report.Unchanged} unchanged, {report.Untranslated} untranslated, " +
            $"{report.Fuzzy} fuzzy (skipped)" +
            (report.Skipped > 0 ? $", {report.Skipped} of other tables (skipped)." : "."));
        return Program.ExitSuccess;
    }

    private static TextImportReport ImportLngm(
        PoCatalog catalog, string name, TextSource source, string outPath, TextWriter output)
    {
        if (source.Kind == TextSourceKind.TxtFile)
        {
            throw new InvalidDataException($"{name}: an lngm translation file goes into {TextSource.LngmName}.");
        }

        (TabFile file, TextImportReport report) = LngmTranslation.Import(catalog, source.Resources, source.Lngm, name);
        string target = source.Kind == TextSourceKind.LngmFile
            ? outPath
            : Path.Combine(outPath, source.LngmFileName);
        Write(target, file.Write());
        output.WriteLine($"Wrote {target}.");
        return report;
    }

    private static TextImportReport ImportTxt(
        PoCatalog catalog, string name, TextSource source, string outPath, TextWriter output)
    {
        if (source.Kind == TextSourceKind.LngmFile)
        {
            throw new InvalidDataException($"{name}: a TXT translation file goes into a TXT table.");
        }

        TextImportReport report = TxtTranslation.Import(catalog, source.Resources, name);
        switch (source.Kind)
        {
            case TextSourceKind.GameFolder:
                TxtResource.WriteAll(source.Packages!, source.Resources);
                (byte[] hdr, byte[] dat) = DatArchive.Write(source.Packages!);
                Write(Path.Combine(outPath, "DATA.HDR"), hdr);
                Write(Path.Combine(outPath, "DATA.DAT"), dat);
                output.WriteLine($"Wrote DATA.HDR and DATA.DAT to {outPath}.");
                break;
            case TextSourceKind.UnpackedFolder:
                var tables = source.Resources.Select(r => (r.Name, Bytes: r.Table.Write())).ToList();
                foreach ((string table, byte[] bytes) in tables)
                {
                    Write(TextSource.UnpackedTablePath(outPath, table), bytes);
                }

                output.WriteLine(
                    $"Wrote {string.Join(", ", tables.Select(t => t.Name))} to " +
                    $"{Path.Combine(outPath, TxtResource.PackageName)}.");
                break;
            default:
                Write(outPath, source.Resources[0].Table.Write());
                output.WriteLine($"Wrote {outPath}.");
                break;
        }

        return report;
    }

    private static void Write(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllBytes(path, bytes);
    }
}
