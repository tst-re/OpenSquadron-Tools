using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// A script of a view, in which names have the meaning of that view.
/// </summary>
/// <param name="Tree">The script.</param>
/// <param name="View">The name of the view.</param>
internal sealed record ClamiFlowPlace(ClamiSyntaxTree Tree, string View);
