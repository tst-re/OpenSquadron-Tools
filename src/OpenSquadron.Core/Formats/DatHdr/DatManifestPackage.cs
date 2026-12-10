namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// One package in the manifest.
/// </summary>
internal sealed class DatManifestPackage
{
    public required string Name { get; set; }

    public int[]? Reserved { get; set; }

    public bool? DirectorySizeBit31 { get; set; }

    public byte[]? HeaderPad { get; set; }

    public List<DatManifestEntry> Entries { get; set; } = [];
}
