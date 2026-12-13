namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// One file of a bundle: a 252-byte directory entry and, in a data bundle, its data.
/// </summary>
public sealed class BundleEntry
{
    /// <summary>Size of the name field, terminator included.</summary>
    public const int NameFieldSize = 200;

    /// <summary>Size of the reserved field at entry offset 0xD0.</summary>
    public const int ReservedD0Size = 44;

    /// <summary>Gets or sets the full path as the game opens it, for example <c>\DIR\NAME.EXT</c>.</summary>
    public required string Name { get; set; }

    /// <summary>Gets or sets the offset of the data, relative to the start of the <c>BNDT</c> payload.</summary>
    public int DataOffset { get; set; }

    /// <summary>Gets or sets the length of the data in bytes.</summary>
    public int DataLength { get; set; }

    /// <summary>
    /// Gets or sets the stored bytes of the name field after the terminator, as they are in the file (still XORed).
    /// The engine does not read them; they are kept so that the bundle can be written back unchanged.
    /// </summary>
    public byte[] NameTail { get; set; } = [];

    /// <summary>Gets or sets the reserved field at entry offset 0xD0 (<c>reserved_D0</c>), never read.</summary>
    public byte[] ReservedD0 { get; set; } = new byte[ReservedD0Size];

    /// <summary>Gets or sets the file data; <see langword="null"/> in a directory-only bundle.</summary>
    public byte[]? Data { get; set; }
}
