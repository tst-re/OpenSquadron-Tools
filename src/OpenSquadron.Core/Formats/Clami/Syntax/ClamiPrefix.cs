namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An operator before its operand: <c>!</c>, <c>~</c>, <c>-</c>, <c>&amp;</c>, <c>++</c> or <c>--</c>.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Operand">The operand.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiPrefix(ClamiSpan Span, string Operator, ClamiExpression Operand) : ClamiExpression(Span);
