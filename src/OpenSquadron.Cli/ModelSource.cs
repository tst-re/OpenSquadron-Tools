using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Cli;

/// <summary>
/// Where <c>osq model</c> finds models: the HOB files with their HMT files in the game folder, in a folder unpacked
/// by <c>osq dat unpack</c>, or one HOB file.
/// </summary>
internal static class ModelSource
{
    /// <summary>
    /// The name suffix of a HOB file.
    /// </summary>
    public const string HobSuffix = "_HOB";

    /// <summary>
    /// The name suffix of an HMT file.
    /// </summary>
    public const string HmtSuffix = "_HMT";

    /// <summary>
    /// Finds the models of a source.
    /// </summary>
    /// <param name="path">The game folder, a folder with <c>DATA.HDR</c>, an unpacked folder, or a HOB or HMT
    /// file.</param>
    /// <returns>The models in ordinal order of their paths, and the HOB files without an HMT file.</returns>
    /// <exception cref="IOException">The path does not exist or holds no HOB file.</exception>
    /// <exception cref="InvalidDataException">The archive is damaged.</exception>
    public static (List<ModelFiles> Models, List<string> Unpaired) Open(string path)
    {
        var hob = new SortedDictionary<string, Func<byte[]>>(StringComparer.Ordinal);
        var hmt = new Dictionary<string, Func<byte[]>>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(path))
        {
            string? data = File.Exists(Path.Combine(path, "DATA", "OUT", "DATA.HDR"))
                ? Path.Combine(path, "DATA", "OUT")
                : File.Exists(Path.Combine(path, "DATA.HDR")) ? path
                : null;
            if (data is not null)
            {
                List<DatPackage> packages = DatArchive.Read(
                    File.ReadAllBytes(Path.Combine(data, "DATA.HDR")),
                    File.ReadAllBytes(Path.Combine(data, "DATA.DAT")));
                foreach (DatPackage package in packages)
                {
                    AddNodes(package.Name, package.Entries, hob, hmt);
                }
            }
            else
            {
                foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                {
                    string relative = Path.GetRelativePath(path, file).Replace(Path.DirectorySeparatorChar, '/');
                    Add(relative, () => File.ReadAllBytes(file), hob, hmt);
                }
            }
        }
        else if (File.Exists(path))
        {
            string name = Path.GetFileName(path);
            if (!HasSuffix(name, HobSuffix) && !HasSuffix(name, HmtSuffix))
            {
                throw new IOException($"'{path}' is not a HOB or HMT file (its name ends neither in _HOB nor _HMT).");
            }

            string stem = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, name[..^HobSuffix.Length]);
            string model = Path.GetFileName(stem);
            foreach (string suffix in (string[])[HobSuffix, HmtSuffix])
            {
                string file = stem + suffix;
                if (File.Exists(file))
                {
                    Add(model + suffix, () => File.ReadAllBytes(file), hob, hmt);
                }
            }
        }
        else
        {
            throw new FileNotFoundException($"'{path}' does not exist.", path);
        }

        if (hob.Count == 0)
        {
            throw new IOException($"'{path}' holds no HOB file.");
        }

        var models = new List<ModelFiles>();
        var unpaired = new List<string>();
        foreach ((string model, Func<byte[]> readHob) in hob)
        {
            if (hmt.TryGetValue(model, out Func<byte[]>? readHmt))
            {
                models.Add(new ModelFiles(model, readHob, readHmt));
            }
            else
            {
                unpaired.Add(model);
            }
        }

        return (models, unpaired);
    }

    private static void AddNodes(
        string folder, List<DatNode> nodes, IDictionary<string, Func<byte[]>> hob, Dictionary<string, Func<byte[]>> hmt)
    {
        foreach (DatNode node in nodes)
        {
            string path = $"{folder}/{node.Name}";
            if (node.IsDirectory)
            {
                AddNodes(path, node.Children, hob, hmt);
            }
            else if (node.Data is byte[] bytes)
            {
                Add(path, () => bytes, hob, hmt);
            }
        }
    }

    private static void Add(
        string path, Func<byte[]> read, IDictionary<string, Func<byte[]>> hob, Dictionary<string, Func<byte[]>> hmt)
    {
        if (HasSuffix(path, HobSuffix))
        {
            hob[path[..^HobSuffix.Length]] = read;
        }
        else if (HasSuffix(path, HmtSuffix))
        {
            hmt[path[..^HmtSuffix.Length]] = read;
        }
    }

    private static bool HasSuffix(string name, string suffix) =>
        name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
}
