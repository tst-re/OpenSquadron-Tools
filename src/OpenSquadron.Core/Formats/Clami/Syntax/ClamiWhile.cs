namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A <c>while</c> statement.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Condition">The condition.</param>
/// <param name="Body">The repeated statement.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiWhile(
    ClamiSpan Span,
    ClamiExpression Condition,
    ClamiStatement Body) : ClamiStatement(Span);
