namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An expression as a statement.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Expression">The expression.</param>
/// <param name="EndsWithComma">Whether a <c>,</c> ends the statement and not a <c>;</c>.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiExpressionStatement(
    ClamiSpan Span,
    ClamiExpression Expression,
    bool EndsWithComma) : ClamiStatement(Span);
