namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A number, a character literal or a string literal.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Kind">The kind of literal.</param>
/// <param name="Text">The literal as written, quotes included.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiLiteral(ClamiSpan Span, ClamiTokenKind Kind, string Text) : ClamiExpression(Span);
