namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A procedure with its body.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Name">The name.</param>
/// <param name="NameSpan">Where the name is.</param>
/// <param name="Parameters">The parameters, in order.</param>
/// <param name="Body">The body.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#scopes"/>
public sealed record ClamiProcedure(
    ClamiSpan Span,
    string Name,
    ClamiSpan NameSpan,
    IReadOnlyList<ClamiParameter> Parameters,
    ClamiBlock Body) : ClamiNode(Span);
