using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A token of a parsed script with its role.
/// </summary>
/// <param name="Token">The token: its kind and its bytes in <see cref="ClamiSyntaxTree.Code"/>.</param>
/// <param name="Role">What the token is in the script.</param>
/// <param name="Location">Where the token starts, in the file it comes from.</param>
public readonly record struct ClamiSyntaxToken(ClamiToken Token, ClamiTokenRole Role, SlbLocation Location);
