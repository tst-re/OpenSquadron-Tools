using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A script block of an SLB file: the source code of an object's script or of a view's Enter, Loop or Exit script.
/// </summary>
/// <param name="Kind">The kind of block.</param>
/// <param name="Name">The name after the keyword, trimmed; empty when there is none.</param>
/// <param name="Code">The code as the reader takes it, line ends included, before preprocessing; empty for a block
/// without code.</param>
/// <param name="XCodePath">For <see cref="SlbScriptKind.XCode"/>: the path of the file; otherwise null.</param>
/// <param name="Location">The first line of the block.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#script-blocks"/>
public sealed record SlbScriptBlock(
    SlbScriptKind Kind, string Name, byte[] Code, string? XCodePath, SlbLocation Location)
{
    /// <summary>
    /// Gets the syntax tree of the script with its included files; null for a block without code and when the
    /// scripts are not checked.
    /// </summary>
    public ClamiSyntaxTree? Syntax { get; init; }
}
