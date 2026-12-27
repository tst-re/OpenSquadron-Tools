namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An expression in parentheses.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Inner">The expression between the parentheses.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiParenthesized(ClamiSpan Span, ClamiExpression Inner) : ClamiExpression(Span);
