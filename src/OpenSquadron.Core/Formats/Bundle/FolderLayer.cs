namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// Files on disk in a <see cref="BundleFileSet"/>: a folder or one file, and the root folder that stands for the
/// root of the game's paths (the folder that holds <c>SCOUNDREL</c>).
/// </summary>
internal sealed class FolderLayer : IGameFileLayer
{
    private readonly string? root;
    private readonly string scope;
    private readonly Dictionary<string, string[]> listings = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderLayer"/> class.
    /// </summary>
    /// <param name="scope">The folder or file the layer lists.</param>
    /// <param name="root">The root folder; null when the files have no game name.</param>
    public FolderLayer(string scope, string? root)
    {
        this.scope = scope;
        this.root = root is null ? null : Path.GetFullPath(root);
    }

    /// <inheritdoc/>
    public bool HasNames => root is not null;

    /// <inheritdoc/>
    public GameFile? Find(string name)
    {
        if (root is null)
        {
            return null;
        }

        string current = root;
        string[] parts = name.TrimStart('\\').Split('\\');
        for (int i = 0; i < parts.Length; i++)
        {
            string? match = FindChild(current, parts[i], directory: i < parts.Length - 1);
            if (match is null)
            {
                return null;
            }

            current = match;
        }

        return Create(current);
    }

    /// <inheritdoc/>
    public IEnumerable<GameFile> List()
    {
        IEnumerable<string> paths = Directory.Exists(scope)
            ? Directory.EnumerateFiles(scope, "*", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase)
            : [scope];
        return paths.Select(Create);
    }

    private GameFile Create(string path)
    {
        string? name = null;
        if (root is not null)
        {
            string relative = Path.GetRelativePath(root, Path.GetFullPath(path));
            if (!relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative))
            {
                name = BundleFileSet.ToEntryName("\\" + relative.Replace(Path.DirectorySeparatorChar, '\\'));
            }
        }

        string display = path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        return new GameFile(name, display, () => File.ReadAllBytes(path));
    }

    private string? FindChild(string folder, string part, bool directory)
    {
        if (part.Length == 0 || part is "." or "..")
        {
            return null;
        }

        if (!listings.TryGetValue(folder, out string[]? entries))
        {
            entries = Directory.Exists(folder) ? [.. Directory.EnumerateFileSystemEntries(folder)] : [];
            listings[folder] = entries;
        }

        foreach (string entry in entries)
        {
            if (string.Equals(BundleFileSet.ToUpperAscii(Path.GetFileName(entry)), part, StringComparison.Ordinal)
                && (directory ? Directory.Exists(entry) : File.Exists(entry)))
            {
                return entry;
            }
        }

        return null;
    }
}
