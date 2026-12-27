using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// The place of a node: the file, line and column of its first byte, and its bytes in the preprocessed code.
/// </summary>
/// <param name="Location">Where the node starts, in the file the code comes from.</param>
/// <param name="Start">The offset of the first byte in <see cref="ClamiSyntaxTree.Code"/>.</param>
/// <param name="Length">The length in bytes, from the first token of the node to its last one.</param>
public readonly record struct ClamiSpan(SlbLocation Location, int Start, int Length);
