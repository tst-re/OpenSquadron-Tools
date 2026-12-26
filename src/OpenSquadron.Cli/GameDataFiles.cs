using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Cli;

/// <summary>
/// The files of <c>DATA.DAT</c> for a command: from the archive in the game folder, or from a folder unpacked by
/// <c>osq dat unpack</c>.
/// </summary>
internal static class GameDataFiles
{
    /// <summary>
    /// Finds the files of a folder.
    /// </summary>
    /// <param name="folder">The game folder, a folder with <c>DATA.HDR</c> and <c>DATA.DAT</c>, or an unpacked folder
    /// at any depth.</param>
    /// <returns>For each file its path, with <c>/</c> between the parts and the package first, and a function that
    /// reads it.</returns>
    /// <exception cref="InvalidDataException">The archive is damaged.</exception>
    public static IEnumerable<(string Path, Func<byte[]> Read)> Enumerate(string folder)
    {
        string? data = File.Exists(Path.Combine(folder, "DATA", "OUT", "DATA.HDR"))
            ? Path.Combine(folder, "DATA", "OUT")
            : File.Exists(Path.Combine(folder, "DATA.HDR")) ? folder
            : null;
        if (data is null)
        {
            return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(file =>
                (Path.GetRelativePath(folder, file).Replace(Path.DirectorySeparatorChar, '/'),
                (Func<byte[]>)(() => File.ReadAllBytes(file))));
        }

        List<DatPackage> packages = DatArchive.Read(
            File.ReadAllBytes(Path.Combine(data, "DATA.HDR")), File.ReadAllBytes(Path.Combine(data, "DATA.DAT")));
        return packages.SelectMany(package => EnumerateNodes(package.Name, package.Entries));
    }

    private static IEnumerable<(string Path, Func<byte[]> Read)> EnumerateNodes(string folder, List<DatNode> nodes)
    {
        foreach (DatNode node in nodes)
        {
            string path = $"{folder}/{node.Name}";
            if (node.IsDirectory)
            {
                foreach ((string Path, Func<byte[]> Read) file in EnumerateNodes(path, node.Children))
                {
                    yield return file;
                }
            }
            else if (node.Data is byte[] bytes)
            {
                yield return (path, () => bytes);
            }
        }
    }
}
