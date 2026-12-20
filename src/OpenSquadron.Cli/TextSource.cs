using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Formats.Tab;
using OpenSquadron.Core.Formats.Txt;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Cli;

/// <summary>
/// Where <c>osq text</c> reads the game's texts and where an import writes them: the game folder, a folder
/// unpacked by <c>osq dat unpack</c>, one TXT table or one <c>LNGM.DAT</c>.
/// </summary>
internal sealed class TextSource
{
    /// <summary>
    /// The file name the game opens for the key overrides (case ignored).
    /// </summary>
    public const string LngmName = "LNGM.DAT";

    private TextSource(TextSourceKind kind, string path)
    {
        Kind = kind;
        Path = path;
    }

    /// <summary>
    /// Gets what the source is.
    /// </summary>
    public TextSourceKind Kind { get; }

    /// <summary>
    /// Gets the folder or file the source was opened from.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the packages of <c>DATA.DAT</c>, for a game folder.
    /// </summary>
    public List<DatPackage>? Packages { get; private init; }

    /// <summary>
    /// Gets the TXT tables: those of the source, or for an <c>LNGM.DAT</c> those of the folder given with
    /// <c>--texts</c>.
    /// </summary>
    public List<TxtResource> Resources { get; private init; } = [];

    /// <summary>
    /// Gets the <c>LNGM.DAT</c> of the source; null when there is none.
    /// </summary>
    public TabFile? Lngm { get; private init; }

    /// <summary>
    /// Gets the file name of <see cref="Lngm"/> as stored, or <see cref="LngmName"/>.
    /// </summary>
    public string LngmFileName { get; private init; } = LngmName;

    /// <summary>
    /// Opens a source.
    /// </summary>
    /// <param name="path">A game folder, an unpacked folder, a TXT table or an <c>LNGM.DAT</c>.</param>
    /// <param name="texts">For an <c>LNGM.DAT</c>: the game or unpacked folder with the TXT tables.</param>
    /// <param name="say">For a TXT table whose name is not one of the game's: read it as a SAY table.</param>
    /// <returns>The source.</returns>
    /// <exception cref="IOException">The path does not exist or is no kind of source.</exception>
    /// <exception cref="InvalidDataException">A file is damaged, or an <c>LNGM.DAT</c> has no
    /// <c>--texts</c>.</exception>
    /// <exception cref="NotSupportedException">The file is <c>language.tab</c>, which is not exported.</exception>
    public static TextSource Open(string path, string? texts, bool say)
    {
        if (Directory.Exists(path))
        {
            TextSource folder = OpenFolder(path);
            (TabFile? lngm, string name) = ReadLngm(FindLngm(path));
            return new TextSource(folder.Kind, path)
            {
                Packages = folder.Packages,
                Resources = folder.Resources,
                Lngm = lngm,
                LngmFileName = name,
            };
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"'{path}' does not exist.", path);
        }

        string fileName = System.IO.Path.GetFileName(path);
        if (string.Equals(fileName, "LANGUAGE.TAB", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"{fileName}: the table of the menu scripts is not exported; its English texts are in the scripts.");
        }

        if (string.Equals(fileName, LngmName, StringComparison.OrdinalIgnoreCase))
        {
            if (texts is null)
            {
                throw new InvalidDataException(
                    $"{fileName}: give the game folder or an unpacked folder with --texts; " +
                    "the English texts of its keys are in the TXT tables.");
            }

            (TabFile? lngm, string name) = ReadLngm(path);
            return new TextSource(TextSourceKind.LngmFile, path)
            {
                Resources = OpenFolder(texts).Resources,
                Lngm = lngm,
                LngmFileName = name,
            };
        }

        (string Name, bool IsSay) known = TxtResource.Known.FirstOrDefault(
            k => string.Equals(k.Name, fileName, StringComparison.OrdinalIgnoreCase));
        string tableName = known.Name ?? fileName;
        bool isSay = known.Name is null ? say : known.IsSay;
        return new TextSource(TextSourceKind.TxtFile, path)
        {
            Resources = [new TxtResource(tableName, TextTable.Read(File.ReadAllBytes(path), isSay, tableName))],
        };
    }

    /// <summary>
    /// Tells whether a folder is a game folder or its <c>DATA\OUT</c>, which an import never writes to.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>True for a folder of the game.</returns>
    public static bool IsGameFolder(string folder) =>
        File.Exists(System.IO.Path.Combine(folder, "DATA", "OUT", "DATA.HDR")) ||
        File.Exists(System.IO.Path.Combine(folder, "DATA.HDR"));

    /// <summary>
    /// Gets the path of a table in an unpacked folder.
    /// </summary>
    /// <param name="folder">The unpacked folder.</param>
    /// <param name="name">The table name.</param>
    /// <returns>The path.</returns>
    public static string UnpackedTablePath(string folder, string name) =>
        System.IO.Path.Combine(folder, TxtResource.PackageName, name);

    private static TextSource OpenFolder(string folder)
    {
        string data = System.IO.Path.Combine(folder, "DATA", "OUT");
        if (File.Exists(System.IO.Path.Combine(data, "DATA.HDR")))
        {
            List<DatPackage> packages = DatArchive.Read(
                File.ReadAllBytes(System.IO.Path.Combine(data, "DATA.HDR")),
                File.ReadAllBytes(System.IO.Path.Combine(data, "DATA.DAT")));
            return new TextSource(TextSourceKind.GameFolder, folder)
            {
                Packages = packages,
                Resources = TxtResource.ReadAll(packages),
            };
        }

        if (File.Exists(UnpackedTablePath(folder, TxtResource.Known[0].Name)))
        {
            return new TextSource(TextSourceKind.UnpackedFolder, folder)
            {
                Resources =
                [
                    .. TxtResource.Known.Select(k => new TxtResource(
                        k.Name,
                        TextTable.Read(File.ReadAllBytes(UnpackedTablePath(folder, k.Name)), k.IsSay, k.Name))),
                ],
            };
        }

        throw new IOException(
            $"'{folder}' is neither a game folder (with DATA\\OUT\\DATA.HDR) nor a folder unpacked by osq dat " +
            $"unpack (with {TxtResource.PackageName}\\{TxtResource.Known[0].Name}).");
    }

    private static string? FindLngm(string folder) =>
        Directory.EnumerateFiles(folder).FirstOrDefault(
            f => string.Equals(System.IO.Path.GetFileName(f), LngmName, StringComparison.OrdinalIgnoreCase));

    private static (TabFile? File, string Name) ReadLngm(string? path)
    {
        if (path is null)
        {
            return (null, LngmName);
        }

        string name = System.IO.Path.GetFileName(path);
        return (TabFile.Read(File.ReadAllBytes(path), TabDialect.Config, name), name);
    }
}
