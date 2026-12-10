namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// Contents of the manifest file written by <see cref="DatFolder.Unpack"/>.
/// </summary>
internal sealed class DatManifest
{
    public string Format { get; set; } = "dat-hdr";

    public int Version { get; set; } = 1;

    public List<DatManifestPackage> Packages { get; set; } = [];
}
