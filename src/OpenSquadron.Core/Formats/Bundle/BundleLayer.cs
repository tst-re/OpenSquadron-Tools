namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// The files of one data bundle in a <see cref="BundleFileSet"/>.
/// </summary>
internal sealed class BundleLayer : IGameFileLayer
{
    private readonly Dictionary<string, GameFile> files = new(StringComparer.Ordinal);
    private readonly List<GameFile> order = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BundleLayer"/> class.
    /// </summary>
    /// <param name="bundle">A bundle whose entries have their data.</param>
    /// <param name="displayName">The bundle's name in messages, for example <c>BUNDLE.001</c>.</param>
    public BundleLayer(BundleArchive bundle, string displayName)
    {
        foreach (BundleEntry entry in bundle.Entries)
        {
            if (entry.Data is not byte[] data)
            {
                continue;
            }

            string name = BundleFileSet.ToEntryName(entry.Name);
            var file = new GameFile(name, displayName + "/" + name.TrimStart('\\').Replace('\\', '/'), () => data);
            if (files.TryAdd(name, file))
            {
                order.Add(file);
            }
        }
    }

    /// <inheritdoc/>
    public bool HasNames => true;

    /// <inheritdoc/>
    public GameFile? Find(string name) => files.GetValueOrDefault(name);

    /// <inheritdoc/>
    public IEnumerable<GameFile> List() => order;
}
