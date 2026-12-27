namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An expression left out before a delimiter; the engine gives it the value 1.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiEmptyExpression(ClamiSpan Span) : ClamiExpression(Span);
