namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An assignment.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Operator"><c>=</c> or a compound operator such as <c>+=</c>.</param>
/// <param name="Target">The variable or element that gets the value.</param>
/// <param name="Value">The right side.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiAssignment(
    ClamiSpan Span,
    string Operator,
    ClamiExpression Target,
    ClamiExpression Value) : ClamiExpression(Span);
