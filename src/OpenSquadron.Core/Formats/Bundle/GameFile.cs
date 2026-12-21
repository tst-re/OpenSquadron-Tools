namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// A file of a <see cref="BundleFileSet"/>: an entry of a bundle or a file on disk.
/// </summary>
public sealed class GameFile
{
    private readonly Func<byte[]> read;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameFile"/> class.
    /// </summary>
    /// <param name="name">The name the game opens the file by, as a bundle stores it, or null.</param>
    /// <param name="displayPath">The path shown in messages.</param>
    /// <param name="read">Reads the whole file.</param>
    public GameFile(string? name, string displayPath, Func<byte[]> read)
    {
        Name = name;
        DisplayPath = displayPath;
        this.read = read;
    }

    /// <summary>
    /// Gets the name the game opens the file by, in the form of a bundle entry name: a leading <c>\</c>, upper case,
    /// for example <c>\SCOUNDREL\DATA\FETT\ROGUE\VIEW.SLB</c>; null for a file outside any root folder.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Gets the path shown in messages: the bundle file and the entry path, or the file path on disk.
    /// </summary>
    public string DisplayPath { get; }

    /// <summary>
    /// Reads the whole file.
    /// </summary>
    /// <returns>The bytes of the file.</returns>
    public byte[] Read() => read();
}
