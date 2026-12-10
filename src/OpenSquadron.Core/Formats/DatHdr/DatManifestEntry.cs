namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// One entry in the manifest; values equal to the defaults are left out.
/// </summary>
internal sealed class DatManifestEntry
{
    public required string Name { get; set; }

    public int Flags { get; set; }

    public byte? ReservedD { get; set; }

    public int? UncompressedSize { get; set; }

    public int? DataSizeField { get; set; }

    public byte[]? PadBefore { get; set; }

    public byte[]? PadEnd { get; set; }

    public List<DatManifestEntry>? Children { get; set; }
}
