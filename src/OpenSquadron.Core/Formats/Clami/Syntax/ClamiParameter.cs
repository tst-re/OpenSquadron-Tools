namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A parameter of a procedure.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="TypeName">The type.</param>
/// <param name="Name">The name.</param>
/// <param name="NameSpan">Where the name is.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#calls"/>
public sealed record ClamiParameter(
    ClamiSpan Span, string TypeName, string Name, ClamiSpan NameSpan) : ClamiNode(Span);
