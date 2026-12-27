namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A <c>for</c> statement.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Initializers">The expressions of the first part.</param>
/// <param name="Conditions">The expressions of the second part; the last one is the condition.</param>
/// <param name="Steps">The expressions of the third part.</param>
/// <param name="Body">The repeated statement.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiFor(
    ClamiSpan Span,
    IReadOnlyList<ClamiExpression> Initializers,
    IReadOnlyList<ClamiExpression> Conditions,
    IReadOnlyList<ClamiExpression> Steps,
    ClamiStatement Body) : ClamiStatement(Span);
