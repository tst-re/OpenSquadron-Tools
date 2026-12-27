namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// The use of a variable or constant by its name.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Name">The name.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiName(ClamiSpan Span, string Name) : ClamiExpression(Span);
