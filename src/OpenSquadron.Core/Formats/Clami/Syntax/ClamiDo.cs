namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A <c>do</c> statement.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Body">The repeated statement.</param>
/// <param name="Condition">The condition after <c>while</c>.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiDo(ClamiSpan Span, ClamiStatement Body, ClamiExpression Condition) : ClamiStatement(Span);
