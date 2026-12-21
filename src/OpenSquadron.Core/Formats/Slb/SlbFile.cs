namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// An SLB file: one screen of the menu system, its objects, their scripts and the view's scripts.
/// </summary>
/// <remarks>
/// <see cref="SlbChecker"/> reads it and gives the problems it finds; a file the checker stops in has only the parts
/// read up to that point.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md"/>
public sealed class SlbFile
{
    /// <summary>
    /// Gets the header line, without its line end.
    /// </summary>
    public string Header { get; init; } = "";

    /// <summary>
    /// Gets the underlay view; null when the line names none.
    /// </summary>
    public SlbReference? Underlay { get; init; }

    /// <summary>
    /// Gets the object records, in file order.
    /// </summary>
    public IReadOnlyList<SlbObject> Objects { get; init; } = [];

    /// <summary>
    /// Gets the view scripts Enter, Loop and Exit, in this order; fewer when the file ends early.
    /// </summary>
    public IReadOnlyList<SlbScriptBlock> ViewScripts { get; init; } = [];

    /// <summary>
    /// Gets the overlay view; null when the line names none.
    /// </summary>
    public SlbReference? Overlay { get; init; }

    /// <summary>
    /// Gets the <c>/KEY/fallback</c> texts of the file: of its TEXT objects and of the string literals of its
    /// scripts and the files they include, in file order.
    /// </summary>
    public IReadOnlyList<SlbKeyedString> KeyedStrings { get; init; } = [];
}
