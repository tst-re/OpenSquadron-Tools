using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A call in the scripts of a view.
/// </summary>
/// <param name="Call">The call.</param>
/// <param name="Procedure">The procedure the call is in; null outside a procedure.</param>
/// <param name="IsInPublicProcedure">Whether that procedure is <c>public</c>.</param>
internal sealed record SlbViewCall(ClamiCall Call, ClamiProcedure? Procedure, bool IsInPublicProcedure);
