namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An element of an array, or of the memory a pointer variable points to.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Name">The name of the array or pointer.</param>
/// <param name="Index">The index.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#expressions"/>
public sealed record ClamiElement(ClamiSpan Span, string Name, ClamiExpression Index) : ClamiExpression(Span);
