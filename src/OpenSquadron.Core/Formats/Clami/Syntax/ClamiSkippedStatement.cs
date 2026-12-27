namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// Code that is not a valid statement, up to the place where the parser goes on.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiSkippedStatement(ClamiSpan Span) : ClamiStatement(Span);
