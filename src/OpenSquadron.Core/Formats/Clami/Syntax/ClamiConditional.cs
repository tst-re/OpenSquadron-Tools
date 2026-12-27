namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A conditional expression, <c>condition ? whenTrue : whenFalse</c>.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Condition">The condition.</param>
/// <param name="WhenTrue">The value for a condition other than 0.</param>
/// <param name="WhenFalse">The value for the condition 0.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiConditional(
    ClamiSpan Span,
    ClamiExpression Condition,
    ClamiExpression WhenTrue,
    ClamiExpression WhenFalse) : ClamiExpression(Span);
