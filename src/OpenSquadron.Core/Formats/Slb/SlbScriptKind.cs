namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// The kind of a script block, named by the first word of its first line.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#script-blocks"/>
public enum SlbScriptKind
{
    /// <summary><c>CODE count [name]</c>: the next <c>count</c> lines.</summary>
    Code,

    /// <summary><c>FCODE [name]</c>: the lines between <c>FCSTART</c> and <c>FCEND</c>.</summary>
    FCode,

    /// <summary><c>XCODE path [name]</c>: the whole file <c>path</c>.</summary>
    XCode,
}
