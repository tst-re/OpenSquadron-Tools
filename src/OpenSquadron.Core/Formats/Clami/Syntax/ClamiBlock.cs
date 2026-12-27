namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// Statements in braces.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Statements">The statements, in order.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiBlock(ClamiSpan Span, IReadOnlyList<ClamiStatement> Statements) : ClamiStatement(Span);
