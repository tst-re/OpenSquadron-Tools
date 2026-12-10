namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// One package: a named tree of files in <c>DATA.DAT</c>. Combines the engine's <c>struct gsys_resource_dictionary</c>
/// (its entry in <c>DATA.HDR</c>) and <c>struct gsys_resource_file_header</c> (its header in <c>DATA.DAT</c>), both in
/// <c>src/libs/engine/platform/gsys/include/gsys/resource.h</c> and <c>gsys_resource.c</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md#package-dictionary-datahdr">DAT/HDR format: package dictionary</seealso>
public sealed class DatPackage
{
    /// <summary>
    /// Gets or sets the package name from <c>DATA.HDR</c>: at most 15 characters.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the reserved fields <c>reserved_10</c>, <c>reserved_14</c> and <c>reserved_18</c>.
    /// </summary>
    public int[] Reserved { get; set; } = new int[3];

    /// <summary>
    /// Gets or sets bit 31 of <c>directory_size</c> (meaning unknown).
    /// </summary>
    public bool DirectorySizeBit31 { get; set; }

    /// <summary>
    /// Gets or sets the 8 bytes after the package header.
    /// </summary>
    public byte[] HeaderPad { get; set; } = new byte[8];

    /// <summary>
    /// Gets the root-level entries, in stored order.
    /// </summary>
    public List<DatNode> Entries { get; } = [];
}
