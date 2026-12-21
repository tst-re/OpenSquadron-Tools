namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// What a reader does with one line of an object record (<see cref="SlbLineSpec"/>).
/// </summary>
internal enum SlbLineKind
{
    /// <summary>The line is read and skipped.</summary>
    Skip,

    /// <summary>Numbers are read with <c>sscanf</c>.</summary>
    Numbers,

    /// <summary>The line is a trimmed text value.</summary>
    Trimmed,

    /// <summary>Text lines up to a line whose first token is <c>TEND</c>.</summary>
    TextBlock,

    /// <summary>A count line (<c>childCount</c>) and that many trimmed names.</summary>
    Children,
}
