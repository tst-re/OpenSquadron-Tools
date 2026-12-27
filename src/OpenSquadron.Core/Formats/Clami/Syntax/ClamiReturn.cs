namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A <c>return</c> statement.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Value">The returned value; a <see cref="ClamiEmptyExpression"/> when there is none.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiReturn(ClamiSpan Span, ClamiExpression Value) : ClamiStatement(Span);
