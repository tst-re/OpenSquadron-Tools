namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// Attribute bits of a directory entry, stored in its <c>flags</c> field. Engine:
/// <c>enum gsys_resource_entry_flags</c> in <c>src/libs/engine/platform/gsys/include/gsys/resource.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md#entry-flags">DAT/HDR format: entry flags</seealso>
[Flags]
public enum DatEntryAttributes : byte
{
    /// <summary>
    /// No flag set.
    /// </summary>
    None = 0x00,

    /// <summary>
    /// Set on most file entries; the engine does not test it (<c>GSYS_ENTRY_FLAG_UNKNOWN_02</c>).
    /// </summary>
    Unknown02 = 0x02,

    /// <summary>
    /// The file size is <see cref="DatNode.UncompressedSize"/> instead of the data size
    /// (<c>GSYS_ENTRY_FLAG_USE_UNCOMPRESSED_SIZE</c>).
    /// </summary>
    UseUncompressedSize = 0x04,

    /// <summary>
    /// The engine reads the file into its cache on every load (<c>GSYS_ENTRY_FLAG_ALWAYS_CACHE</c>).
    /// </summary>
    AlwaysCache = 0x40,

    /// <summary>
    /// The entry is a directory (<c>GSYS_ENTRY_FLAG_DIRECTORY</c>).
    /// </summary>
    Directory = 0x80,
}
