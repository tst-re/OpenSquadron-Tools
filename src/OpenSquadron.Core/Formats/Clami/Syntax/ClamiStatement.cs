namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A statement of a CLAMI script.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
public abstract record ClamiStatement(ClamiSpan Span) : ClamiNode(Span);
