namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// <c>++</c> or <c>--</c> after its operand.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Operand">The operand.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiPostfix(ClamiSpan Span, string Operator, ClamiExpression Operand) : ClamiExpression(Span);
