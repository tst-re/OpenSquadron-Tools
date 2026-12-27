namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An <c>if</c> statement.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Condition">The condition.</param>
/// <param name="Then">The statement for a condition other than 0.</param>
/// <param name="Else">The statement after <c>else</c>; null when there is none.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiIf(
    ClamiSpan Span,
    ClamiExpression Condition,
    ClamiStatement Then,
    ClamiStatement? Else) : ClamiStatement(Span);
