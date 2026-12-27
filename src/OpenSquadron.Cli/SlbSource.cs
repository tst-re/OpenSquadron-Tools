using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Cli;

/// <summary>
/// Where the <c>osq slb</c> commands find views and scripts: game folders, folders unpacked by
/// <c>osq bundle unpack</c>, other folders and single files, joined into one <see cref="BundleFileSet"/>.
/// </summary>
internal static class SlbSource
{
    /// <summary>
    /// Opens the sources in order; a file that an earlier source also has is read from the earlier one.
    /// </summary>
    /// <param name="paths">The sources.</param>
    /// <param name="root">The root folder for every folder and file source, the folder that holds
    /// <c>SCOUNDREL</c>; null to find it from each source's path.</param>
    /// <param name="output">Receives messages about skipped bundles.</param>
    /// <returns>The files.</returns>
    /// <exception cref="IOException">A path does not exist.</exception>
    /// <exception cref="InvalidDataException">A bundle is damaged.</exception>
    public static BundleFileSet Open(IEnumerable<string> paths, string? root, TextWriter output)
    {
        if (root is not null && !Directory.Exists(root))
        {
            throw new DirectoryNotFoundException($"The root folder '{root}' does not exist.");
        }

        var files = new BundleFileSet();
        foreach (string path in paths)
        {
            if (Directory.Exists(path) && File.Exists(Path.Combine(path, "BUNDLE.000")))
            {
                foreach (string message in files.AddGameFolder(path))
                {
                    output.WriteLine(message);
                }
            }
            else if (Directory.Exists(path) || File.Exists(path))
            {
                files.AddPath(path, root ?? BundleFileSet.FindRoot(path));
            }
            else
            {
                throw new FileNotFoundException($"'{path}' does not exist.", path);
            }
        }

        return files;
    }
}
