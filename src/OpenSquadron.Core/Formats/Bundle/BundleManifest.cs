namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// Contents of the manifest file written by <see cref="BundleFolder.Unpack"/>; values equal to the defaults of the
/// original files are left out.
/// </summary>
internal sealed class BundleManifest
{
    public string Format { get; set; } = "bundle";

    public int Version { get; set; } = 1;

    public BundleKind Kind { get; set; }

    public byte HashMode { get; set; }

    public int SlotCount { get; set; }

    public byte XorKey { get; set; }

    public byte[]? Reserved01 { get; set; }

    public byte[]? Reserved0F { get; set; }

    /// <summary>The stored hash table, only when it differs from <see cref="BundleArchive.BuildHashTable"/>.</summary>
    public ushort[]? HashTable { get; set; }

    public List<BundleManifestEntry> Entries { get; set; } = [];
}
