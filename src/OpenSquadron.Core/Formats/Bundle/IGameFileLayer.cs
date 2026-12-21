namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// One source of a <see cref="BundleFileSet"/>: a bundle or a folder on disk.
/// </summary>
internal interface IGameFileLayer
{
    /// <summary>
    /// Gets a value indicating whether the layer can find files by name.
    /// </summary>
    public bool HasNames { get; }

    /// <summary>
    /// Finds a file by its entry name.
    /// </summary>
    /// <param name="name">The entry name, from <see cref="BundleFileSet.ToEntryName"/>.</param>
    /// <returns>The file, or null when the layer does not have it.</returns>
    public GameFile? Find(string name);

    /// <summary>
    /// Lists the files the layer was added for, in a fixed order.
    /// </summary>
    /// <returns>The files.</returns>
    public IEnumerable<GameFile> List();
}
