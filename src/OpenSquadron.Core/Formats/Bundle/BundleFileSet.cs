using System.Text;

namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// The files the game opens by path, as its bundle layer finds them: from bundles, from a game folder or from
/// folders on disk, searched in the order they were added.
/// </summary>
/// <remarks>
/// A path is found as the engine's bundle layer looks it up (<c>bundle_Open_51ED88</c>): a path without a leading
/// <c>\</c> is relative to the data path <see cref="DataPath"/>, a run of <c>\</c> counts as one <c>\</c>, and case
/// is ignored. A folder on disk takes part with its root folder, the folder that stands for <c>\</c> and so holds
/// <c>SCOUNDREL</c>, as a folder written by <c>osq bundle unpack</c> does.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/filio.md"/>
public sealed class BundleFileSet
{
    /// <summary>
    /// The data path the game gives the bundle layer; relative paths are looked up under it.
    /// </summary>
    public const string DataPath = @"\SCOUNDREL\DATA\FETT\";

    /// <summary>
    /// The number of bundle files the game tries: <c>BUNDLE.000</c> to <c>BUNDLE.049</c>.
    /// </summary>
    public const int MaxBundleCount = 50;

    /// <summary>
    /// The name of the top folder of the game's paths.
    /// </summary>
    public const string RootFolderName = "SCOUNDREL";

    private readonly List<IGameFileLayer> layers = [];

    /// <summary>
    /// Gets a value indicating whether the set can find any file by its game path: it has a bundle or a folder with a
    /// root folder.
    /// </summary>
    public bool HasNames => layers.Any(l => l.HasNames);

    /// <summary>
    /// Converts a path as the game opens it to an entry name: relative paths get <see cref="DataPath"/> in front,
    /// a run of <c>\</c> becomes one <c>\</c>, and letters become upper case.
    /// </summary>
    /// <param name="path">The path, for example <c>rogue\\scripts\\globals.s</c> or <c>\SCOUNDREL\DATA\FETT\x.slb</c>.
    /// </param>
    /// <returns>The entry name, for example <c>\SCOUNDREL\DATA\FETT\ROGUE\SCRIPTS\GLOBALS.S</c>.</returns>
    public static string ToEntryName(string path)
    {
        var name = new StringBuilder(path.StartsWith('\\') ? "" : DataPath);
        for (int i = 0; i < path.Length; i++)
        {
            if (path[i] != '\\' || i + 1 >= path.Length || path[i + 1] != '\\')
            {
                name.Append(path[i]);
            }
        }

        return ToUpperAscii(name.ToString());
    }

    /// <summary>
    /// Converts the letters <c>a</c> to <c>z</c> to upper case, as the engine's <c>toupper</c> does; other characters
    /// stay.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in upper case.</returns>
    public static string ToUpperAscii(string text) =>
        string.Create(text.Length, text, (span, source) =>
        {
            for (int i = 0; i < source.Length; i++)
            {
                span[i] = source[i] is >= 'a' and <= 'z' ? (char)(source[i] - 32) : source[i];
            }
        });

    /// <summary>
    /// Finds the root folder of a path on disk: the folder itself when it holds <see cref="RootFolderName"/>, or the
    /// folder above the nearest folder of that name the path lies in.
    /// </summary>
    /// <param name="path">A folder or file.</param>
    /// <returns>The root folder, or null when the path has none.</returns>
    public static string? FindRoot(string path)
    {
        string full = Path.GetFullPath(path);
        if (Directory.Exists(full) && Directory.EnumerateDirectories(full).Any(d =>
            string.Equals(Path.GetFileName(d), RootFolderName, StringComparison.OrdinalIgnoreCase)))
        {
            return full;
        }

        for (DirectoryInfo? folder = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full).Directory;
            folder is not null;
            folder = folder.Parent)
        {
            if (string.Equals(folder.Name, RootFolderName, StringComparison.OrdinalIgnoreCase))
            {
                return folder.Parent?.FullName;
            }
        }

        return null;
    }

    /// <summary>
    /// Adds the files of a data bundle.
    /// </summary>
    /// <param name="bundle">A bundle read with its data.</param>
    /// <param name="displayName">The bundle's name in messages, for example <c>BUNDLE.001</c>.</param>
    public void AddBundle(BundleArchive bundle, string displayName) => layers.Add(new BundleLayer(bundle, displayName));

    /// <summary>
    /// Adds the bundles of a game folder (the folder with <c>BUNDLE.000</c>) in the order the game loads them. The
    /// data of a directory-only bundle is read from the bundle of the same name in the folder <c>DATA</c>.
    /// </summary>
    /// <param name="folder">The game folder.</param>
    /// <returns>Messages about the bundle files that were skipped, as the game skips them.</returns>
    /// <exception cref="InvalidDataException">A bundle is damaged.</exception>
    public List<string> AddGameFolder(string folder)
    {
        var skipped = new List<string>();
        for (int index = 0; index < MaxBundleCount; index++)
        {
            string name = $"BUNDLE.{index:D3}";
            string path = Path.Combine(folder, name);
            if (!File.Exists(path))
            {
                break;
            }

            byte[] bytes = File.ReadAllBytes(path);
            if (!IsBundle(bytes))
            {
                skipped.Add($"{name}: skipped, not a bundle.");
                continue;
            }

            BundleArchive bundle = BundleArchive.Read(bytes, name);
            if (bundle.Kind == BundleKind.DirectoryOnly)
            {
                string dataPath = Path.Combine(folder, "DATA", name);
                if (!File.Exists(dataPath))
                {
                    skipped.Add($"{name}: skipped, a directory-only bundle without DATA/{name}.");
                    continue;
                }

                bundle = BundleArchive.Read(File.ReadAllBytes(dataPath), "DATA/" + name);
            }

            AddBundle(bundle, name);
        }

        return skipped;
    }

    /// <summary>
    /// Adds the files under a folder, or one file.
    /// </summary>
    /// <param name="path">The folder or file.</param>
    /// <param name="root">The root folder of the files; null when they have none.</param>
    public void AddPath(string path, string? root) => layers.Add(new FolderLayer(path, root));

    /// <summary>
    /// Finds a file by the path the game opens it with.
    /// </summary>
    /// <param name="path">The path, as for <see cref="ToEntryName"/>.</param>
    /// <returns>The file of the first source that has it, or null.</returns>
    public GameFile? Find(string path)
    {
        string name = ToEntryName(path);
        foreach (IGameFileLayer layer in layers)
        {
            if (layer.Find(name) is GameFile file)
            {
                return file;
            }
        }

        return null;
    }

    /// <summary>
    /// Lists the files the sources were added for: every file of a bundle, every file under a folder, a single file.
    /// A file whose name an earlier source also has is left out, as the game reads the earlier one.
    /// </summary>
    /// <returns>The files, by source and in a fixed order in each.</returns>
    public IEnumerable<GameFile> List()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < layers.Count; i++)
        {
            foreach (GameFile file in layers[i].List())
            {
                if (file.Name is null)
                {
                    yield return file;
                }
                else if (seen.Add(file.Name) && !layers.Take(i).Any(l => l.Find(file.Name) is not null))
                {
                    yield return file;
                }
            }
        }
    }

    private static bool IsBundle(byte[] bytes) =>
        bytes.Length >= 4 && bytes[0] == (byte)'B' && bytes[1] == (byte)'U' && bytes[2] == (byte)'N' &&
        bytes[3] == (byte)'D';
}
