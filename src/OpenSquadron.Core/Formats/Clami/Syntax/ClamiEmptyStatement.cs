namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A delimiter without a statement before it.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiEmptyStatement(ClamiSpan Span) : ClamiStatement(Span);
