namespace OpenSquadron.Core.Formats.Tab;

/// <summary>
/// One line of a TAB file, decrypted, as stored.
/// </summary>
public sealed class TabLine
{
    /// <summary>
    /// Gets or sets the bytes of the line, without its line end.
    /// </summary>
    public required byte[] Content { get; set; }

    /// <summary>
    /// Gets or sets the run of CR and LF bytes that ends the line; empty for a last line without one.
    /// </summary>
    public byte[] End { get; set; } = [];
}
