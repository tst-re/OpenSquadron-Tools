namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// An expression of a CLAMI script.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
public abstract record ClamiExpression(ClamiSpan Span) : ClamiNode(Span);
