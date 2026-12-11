namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// A file or a directory of a package directory, with what is needed to write it back unchanged. Engine:
/// <c>struct gsys_resource_entry</c> in <c>src/libs/engine/platform/gsys/include/gsys/resource.h</c>; the tree is
/// rebuilt from its <c>subtree_bytes</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md#directory-entry">DAT/HDR format: directory entry</seealso>
public sealed class DatNode
{
    /// <summary>
    /// Gets or sets the entry name: at most 15 characters, no <c>/</c>.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the flag bits as stored.
    /// </summary>
    public DatEntryAttributes Flags { get; set; }

    /// <summary>
    /// Gets or sets the reserved byte at offset 0x0D (<c>reserved_D</c>).
    /// </summary>
    public byte ReservedD { get; set; }

    /// <summary>
    /// Gets or sets the stored <c>uncompressed_size</c>; -1 when not used.
    /// </summary>
    public int UncompressedSize { get; set; } = -1;

    /// <summary>
    /// Gets or sets the stored <c>data_size</c> of a file with <see cref="DatEntryAttributes.UseUncompressedSize"/>,
    /// where the data length comes from <see cref="UncompressedSize"/>. Null for other entries.
    /// </summary>
    public int? DataSizeField { get; set; }

    /// <summary>
    /// Gets or sets bytes stored between the previous data and this entry's data, beyond alignment.
    /// </summary>
    public byte[]? PadBefore { get; set; }

    /// <summary>
    /// Gets or sets bytes that end a directory's data range after its last file, beyond alignment.
    /// </summary>
    public byte[]? PadEnd { get; set; }

    /// <summary>
    /// Gets or sets the file data; null for a directory.
    /// </summary>
    public byte[]? Data { get; set; }

    /// <summary>
    /// Gets the entries of a directory, in stored order.
    /// </summary>
    public List<DatNode> Children { get; } = [];

    /// <summary>
    /// Gets a value indicating whether the entry is a directory.
    /// </summary>
    public bool IsDirectory => (Flags & DatEntryAttributes.Directory) != 0;

    /// <summary>
    /// Gets the number of entries in this subtree, this entry included.
    /// </summary>
    public int Span => 1 + Children.Sum(c => c.Span);
}
