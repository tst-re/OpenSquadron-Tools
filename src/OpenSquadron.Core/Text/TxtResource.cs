using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Formats.Txt;

namespace OpenSquadron.Core.Text;

/// <summary>
/// A TXT resource of <c>DATA.DAT</c> with its name.
/// </summary>
/// <param name="Name">The resource name, for example <c>front_TXT</c>.</param>
/// <param name="Table">The table.</param>
public sealed record TxtResource(string Name, TextTable Table)
{
    /// <summary>
    /// The package of <c>DATA.DAT</c> that holds the TXT resources.
    /// </summary>
    public const string PackageName = "data";

    /// <summary>
    /// Gets the TXT resources the game loads, in the order the translation files list them, and whether each is a
    /// SAY table.
    /// </summary>
    public static IReadOnlyList<(string Name, bool IsSay)> Known { get; } =
    [
        ("front_TXT", false),
        ("game_TXT", false),
        ("voice_TXT", true),
    ];

    /// <summary>
    /// Reads the TXT resources from the packages of <c>DATA.DAT</c>.
    /// </summary>
    /// <param name="packages">The packages, as <see cref="DatArchive.Read"/> gives them.</param>
    /// <returns>The resources in the order of <see cref="Known"/>.</returns>
    /// <exception cref="InvalidDataException">A resource is missing or damaged.</exception>
    /// <exception cref="NotSupportedException">A resource is stored in a way the tools cannot write back.</exception>
    public static List<TxtResource> ReadAll(IReadOnlyList<DatPackage> packages) =>
        [.. Known.Select(k =>
            new TxtResource(k.Name, TextTable.Read(Find(packages, k.Name).Data ?? [], k.IsSay, k.Name)))];

    /// <summary>
    /// Stores the tables back into the packages of <c>DATA.DAT</c>.
    /// </summary>
    /// <param name="packages">The packages the resources were read from.</param>
    /// <param name="resources">The resources.</param>
    /// <exception cref="InvalidDataException">A table does not fit the format.</exception>
    public static void WriteAll(IReadOnlyList<DatPackage> packages, IEnumerable<TxtResource> resources)
    {
        foreach (TxtResource resource in resources)
        {
            Find(packages, resource.Name).Data = resource.Table.Write();
        }
    }

    private static DatNode Find(IReadOnlyList<DatPackage> packages, string name)
    {
        DatPackage package = packages.FirstOrDefault(p => p.Name == PackageName)
            ?? throw new InvalidDataException($"DATA.DAT has no package '{PackageName}'.");
        DatNode node = package.Entries.FirstOrDefault(n => n.Name == name && !n.IsDirectory)
            ?? throw new InvalidDataException($"Package '{PackageName}' has no resource '{name}'.");
        if (node.Flags != DatEntryAttributes.None)
        {
            throw new NotSupportedException(
                $"Resource '{name}' has flags 0x{(byte)node.Flags:X2}; a plain entry is expected.");
        }

        return node;
    }
}
