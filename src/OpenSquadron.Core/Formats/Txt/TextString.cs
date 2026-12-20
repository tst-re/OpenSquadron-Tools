namespace OpenSquadron.Core.Formats.Txt;

/// <summary>
/// One string of a TXT language block, decrypted.
/// </summary>
public sealed class TextString
{
    /// <summary>
    /// Gets or sets the bytes of the string, without the NUL that ends it.
    /// </summary>
    public required byte[] Text { get; set; }

    /// <summary>
    /// Gets or sets the decrypted bytes after the NUL up to the next string: the pad byte that keeps the next string
    /// at an even offset and, after the last string, the bytes left over at the end of the block.
    /// </summary>
    public byte[] Tail { get; set; } = [];

    /// <summary>
    /// Gets the length the string takes in its block: text, NUL and tail.
    /// </summary>
    public int StoredLength => Text.Length + 1 + Tail.Length;
}
