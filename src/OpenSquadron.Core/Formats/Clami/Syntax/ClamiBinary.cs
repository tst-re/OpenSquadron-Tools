namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An operator between two operands, grouped by the levels of the operators as in C.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiBinary(
    ClamiSpan Span,
    string Operator,
    ClamiExpression Left,
    ClamiExpression Right) : ClamiExpression(Span);
