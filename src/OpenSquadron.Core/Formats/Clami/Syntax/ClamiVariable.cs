namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A variable of a declaration.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Name">The name.</param>
/// <param name="NameSpan">Where the name is.</param>
/// <param name="Size">The size between the brackets of an array; null for a single variable.</param>
/// <param name="Initializers">The initial values: none, one, or the values between the braces.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#variables"/>
public sealed record ClamiVariable(
    ClamiSpan Span,
    string Name,
    ClamiSpan NameSpan,
    ClamiExpression? Size,
    IReadOnlyList<ClamiExpression> Initializers) : ClamiNode(Span);
