namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// One entry in the manifest, in directory order.
/// </summary>
internal sealed class BundleManifestEntry
{
    public required string Name { get; set; }

    /// <summary>Offset in <c>BNDT</c>: keeps the order of the data, which differs from the directory order.</summary>
    public int DataOffset { get; set; }

    /// <summary>Length of the data; only in a directory-only bundle, which has no files to take it from.</summary>
    public int? DataLength { get; set; }

    /// <summary>
    /// Stored bytes after the name's terminator, in hex, without the zero bytes at the end; left out when all are zero.
    /// </summary>
    public string? NameTail { get; set; }

    public byte[]? ReservedD0 { get; set; }
}
