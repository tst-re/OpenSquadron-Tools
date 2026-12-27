namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A node of the syntax tree of a CLAMI script.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
public abstract record ClamiNode(ClamiSpan Span);
