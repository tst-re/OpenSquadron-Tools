using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// A place that hands on an address: an argument of a call, an assignment to another variable, or a
/// <c>return</c>.
/// </summary>
/// <param name="Call">The call; null for the others.</param>
/// <param name="Argument">The index of the argument, from 0.</param>
/// <param name="Target">The variable that gets the address, or the procedure that returns it; null for a call and
/// for a store in memory that a variable points to.</param>
/// <param name="Place">The script of the place.</param>
/// <param name="Store">The assignment; null for a call, a declaration and a <c>return</c>.</param>
internal sealed record ClamiFlowPass(
    ClamiCall? Call, int Argument, ClamiFlowNode? Target, ClamiFlowPlace Place,
    ClamiAssignment? Store = null);
