using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Tests.Text;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq text</c> through <see cref="Program.Run"/>: arguments, exit codes, files and output on a synthetic game
/// folder.
/// </summary>
public sealed class TextCommandTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "osq-cli-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string game;
    private readonly byte[] hdr;
    private readonly byte[] dat;

    public TextCommandTests()
    {
        (hdr, dat) = DatArchive.Write([TxtSample.Package()]);
        game = Path.Combine(root, "game");
        string data = Path.Combine(game, "DATA", "OUT");
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(data, "DATA.HDR"), hdr);
        File.WriteAllBytes(Path.Combine(data, "DATA.DAT"), dat);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private string Export()
    {
        string folder = Path.Combine(root, "po");
        Assert.Equal(Program.ExitSuccess, Run("text", "export", game, folder).Code);
        return folder;
    }

    [Fact]
    public void Export_writes_a_file_per_language_and_the_lngm_template()
    {
        string folder = Path.Combine(root, "po");

        (int code, string output, string error) = Run("text", "export", game, folder);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Equal(
            ["lngm.po", "txt-de.po", "txt-en.po", "txt-es.po", "txt-fr.po", "txt-it.po"],
            Directory.EnumerateFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Contains("txt-de.po        7 messages", output, StringComparison.Ordinal);
        Assert.Contains("lngm.po is a template", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Import_of_an_unchanged_file_writes_the_same_archive()
    {
        string folder = Export();
        string target = Path.Combine(root, "out");

        (int code, string output, _) = Run("text", "import", Path.Combine(folder, "txt-fr.po"), game, target);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("0 changed, 7 unchanged", output, StringComparison.Ordinal);
        Assert.Equal(hdr, File.ReadAllBytes(Path.Combine(target, "DATA.HDR")));
        Assert.Equal(dat, File.ReadAllBytes(Path.Combine(target, "DATA.DAT")));
    }

    [Fact]
    public void Import_of_a_translated_lngm_file_writes_lngm_dat()
    {
        string folder = Export();
        string po = Path.Combine(folder, "lngm.po");
        File.WriteAllText(po, File.ReadAllText(po)
            .Replace("\"Language: \\n\"", "\"Language: it\\n\"", StringComparison.Ordinal)
            .Replace(
                "msgid \"Hold your course\"\nmsgstr \"\"",
                "msgid \"Hold your course\"\nmsgstr \"Mantieni la rotta\"",
                StringComparison.Ordinal));
        string target = Path.Combine(root, "out");

        (int code, string output, string error) = Run("text", "import", po, game, target);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Contains("1 changed", output, StringComparison.Ordinal);
        Assert.Equal("LANGID\tit\r\nPILOT01\tMantieni la rotta\r\n", File.ReadAllText(Path.Combine(target, "LNGM.DAT")));
    }

    [Fact]
    public void Import_into_the_game_folder_is_refused()
    {
        string folder = Export();

        string data = Path.Combine(game, "DATA", "OUT");

        (int code, _, string error) = Run("text", "import", Path.Combine(folder, "txt-de.po"), game, data);

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: ", error, StringComparison.Ordinal);
        Assert.Equal(dat, File.ReadAllBytes(Path.Combine(game, "DATA", "OUT", "DATA.DAT")));
    }

    [Fact]
    public void Problem_in_the_file_is_an_error_and_nothing_is_written()
    {
        string folder = Export();
        string po = Path.Combine(folder, "txt-de.po");
        string text = File.ReadAllText(po);
        text = text.Replace("msgstr \"Hinterhalt\"", "msgstr \"\\\\KEY\\\\x\"", StringComparison.Ordinal);
        File.WriteAllText(po, text);
        string target = Path.Combine(root, "out");

        (int code, string output, string error) = Run("text", "import", po, game, target);

        Assert.Equal(Program.ExitError, code);
        Assert.Empty(output);
        Assert.Contains("starts with a backslash", error, StringComparison.Ordinal);
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public void Export_into_a_folder_that_is_not_empty_is_an_error()
    {
        string folder = Export();

        Assert.Equal(Program.ExitError, Run("text", "export", game, folder).Code);
    }

    [Fact]
    public void Missing_argument_prints_the_usage()
    {
        (int code, string output, string error) = Run("text", "import", "file.po");

        Assert.Equal(Program.ExitUsage, code);
        Assert.Empty(output);
        Assert.Contains("source", error, StringComparison.Ordinal);
    }

    private string Unpacked()
    {
        string folder = Path.Combine(root, "unpacked");
        DatFolder.Unpack([TxtSample.Package()], folder);
        return folder;
    }

    private string WriteFile(string name, byte[] bytes)
    {
        string folder = Path.Combine(root, "files");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private static void Translate(string po, string context, string translation)
    {
        string text = File.ReadAllText(po);
        int at = text.IndexOf($"msgctxt \"{context}\"", StringComparison.Ordinal);
        int msgstr = text.IndexOf("msgstr \"", at, StringComparison.Ordinal) + "msgstr \"".Length;
        int end = text.IndexOf('"', msgstr);
        File.WriteAllText(po, text[..msgstr] + translation + text[end..]);
    }

    [Fact]
    public void Unpacked_folder_is_exported_and_imported_in_place()
    {
        string folder = Unpacked();
        string po = Path.Combine(root, "po");
        Assert.Equal(Program.ExitSuccess, Run("text", "export", folder, po).Code);
        Translate(Path.Combine(po, "txt-de.po"), "game_TXT#1", "Fliegt jetzt zur Basis.");

        (int code, string output, string error) = Run("text", "import", Path.Combine(po, "txt-de.po"), folder, folder);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Empty(error);
        Assert.Contains("1 changed", output, StringComparison.Ordinal);
        Assert.Equal(TxtSample.Front(), File.ReadAllBytes(Path.Combine(folder, "data", "front_TXT")));
        Assert.NotEqual(TxtSample.Game(), File.ReadAllBytes(Path.Combine(folder, "data", "game_TXT")));
        Assert.Equal(Program.ExitSuccess, Run("dat", "pack", folder, Path.Combine(root, "packed")).Code);
    }

    [Fact]
    public void Single_table_is_exported_alone()
    {
        string table = WriteFile("voice_TXT", TxtSample.Voice());
        string po = Path.Combine(root, "po");

        (int code, string output, _) = Run("text", "export", table, po);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Equal(5, Directory.EnumerateFiles(po).Count());
        Assert.Contains("txt-en.po        2 messages", output, StringComparison.Ordinal);
    }

    [Fact]
    public void File_exported_from_all_tables_imports_into_one_table_in_place()
    {
        string folder = Export();
        Translate(Path.Combine(folder, "txt-it.po"), "voice_TXT#0", "Tieni la rotta");
        Translate(Path.Combine(folder, "txt-it.po"), "front_TXT#0", "Imboscata all'alba");
        string table = WriteFile("voice_TXT", TxtSample.Voice());

        (int code, string output, _) = Run("text", "import", Path.Combine(folder, "txt-it.po"), table, table);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains(
            "1 changed, 1 unchanged, 0 untranslated, 0 fuzzy (skipped), 5 of other tables",
            output,
            StringComparison.Ordinal);
        Assert.NotEqual(TxtSample.Voice(), File.ReadAllBytes(table));
    }

    [Fact]
    public void Table_with_another_name_needs_say_to_be_read_as_a_say_table()
    {
        string table = WriteFile("subtitles.bin", TxtSample.Voice());
        string po = Path.Combine(root, "po");

        Assert.Equal(Program.ExitSuccess, Run("text", "export", table, po, "--say").Code);
        Assert.Contains(
            "msgctxt \"subtitles.bin#0\"\nmsgid \"Hold your course\"",
            File.ReadAllText(Path.Combine(po, "txt-en.po")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Lngm_file_needs_the_tables_for_its_english_texts()
    {
        string lngm = WriteFile("LNGM.DAT", "LANGID\tfr\r\nPILOT01\tGardez le cap\r\n"u8.ToArray());
        string po = Path.Combine(root, "po");

        (int code, _, string error) = Run("text", "export", lngm, po);
        Assert.Equal(Program.ExitError, code);
        Assert.Contains("--texts", error, StringComparison.Ordinal);

        Assert.Equal(Program.ExitSuccess, Run("text", "export", lngm, po, "--texts", game).Code);
        Assert.Equal(["lngm.po"], Directory.EnumerateFiles(po).Select(Path.GetFileName));
        Translate(Path.Combine(po, "lngm.po"), "BRIEF", "Volez vers la base.");
        Assert.Equal(
            Program.ExitSuccess,
            Run("text", "import", Path.Combine(po, "lngm.po"), lngm, lngm, "--texts", game).Code);
        Assert.Equal(
            "LANGID\tfr\r\nPILOT01\tGardez le cap\r\nBRIEF\tVolez vers la base.\r\n",
            File.ReadAllText(lngm));
    }

    [Fact]
    public void Kind_of_file_and_kind_of_source_must_match()
    {
        string folder = Export();
        string table = WriteFile("front_TXT", TxtSample.Front());
        string lngm = WriteFile("LNGM.DAT", "PILOT01\tx\r\n"u8.ToArray());

        Assert.Equal(Program.ExitError, Run("text", "import", Path.Combine(folder, "lngm.po"), table, table).Code);
        Assert.Equal(
            Program.ExitError,
            Run("text", "import", Path.Combine(folder, "txt-de.po"), lngm, lngm, "--texts", game).Code);
    }

    [Fact]
    public void Language_tab_is_not_exported()
    {
        string tab = WriteFile("LANGUAGE.TAB", "0001AUDIO\tmax\r\n"u8.ToArray());

        (int code, _, string error) = Run("text", "export", tab, Path.Combine(root, "po"));

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("menu scripts", error, StringComparison.Ordinal);
    }

    [Fact]
    public void File_in_the_game_folder_is_not_written()
    {
        string folder = Export();
        string lngm = Path.Combine(game, "LNGM.DAT");
        File.WriteAllText(lngm, "PILOT01\tx\r\n");
        Translate(Path.Combine(folder, "lngm.po"), "BRIEF", "y");

        (int code, _, string error) =
            Run("text", "import", Path.Combine(folder, "lngm.po"), lngm, lngm, "--texts", game);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("folder of the game", error, StringComparison.Ordinal);
        Assert.Equal("PILOT01\tx\r\n", File.ReadAllText(lngm));
    }

    [Fact]
    public void Folder_that_is_no_source_is_an_error()
    {
        Directory.CreateDirectory(Path.Combine(root, "empty"));

        (int code, _, string error) = Run("text", "export", Path.Combine(root, "empty"), Path.Combine(root, "po"));

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("neither a game folder", error, StringComparison.Ordinal);
    }
}
