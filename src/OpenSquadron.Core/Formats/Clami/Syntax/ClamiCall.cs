namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A call of a procedure or of a builtin function.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Name">The name of the function.</param>
/// <param name="Arguments">The arguments, in order.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#calls"/>
public sealed record ClamiCall(
    ClamiSpan Span,
    string Name,
    IReadOnlyList<ClamiExpression> Arguments) : ClamiExpression(Span);
