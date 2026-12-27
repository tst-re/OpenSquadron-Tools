using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// A name in a script with what its values are looked up by.
/// </summary>
/// <param name="Start">The offset of the name in the code of the script.</param>
/// <param name="Call">The call with this name, or the call that a builtin constant is an argument of.</param>
/// <param name="Name">The name or element, in an expression.</param>
/// <param name="Values">The values that a declaration or assignment gives to the name.</param>
/// <param name="Place">The script.</param>
internal sealed record ClamiFlowUse(
    int Start,
    ClamiCall? Call,
    ClamiExpression? Name,
    IReadOnlyList<ClamiExpression>? Values,
    ClamiFlowPlace Place);
