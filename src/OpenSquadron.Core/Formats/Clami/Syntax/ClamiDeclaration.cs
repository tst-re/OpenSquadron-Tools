namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A declaration of variables, of a procedure, or of variables and then a procedure.
/// </summary>
/// <param name="Span">Where the node is in the code.</param>
/// <param name="Modifier">The word before the type.</param>
/// <param name="TypeName">The type, for example <c>long</c>; <c>#define</c> for a <c>#define</c> directive.</param>
/// <param name="Variables">The variables, in order.</param>
/// <param name="Procedure">The procedure that ends the declaration; null when there is none.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#statements"/>
public sealed record ClamiDeclaration(
    ClamiSpan Span,
    ClamiModifier Modifier,
    string TypeName,
    IReadOnlyList<ClamiVariable> Variables,
    ClamiProcedure? Procedure) : ClamiStatement(Span);
