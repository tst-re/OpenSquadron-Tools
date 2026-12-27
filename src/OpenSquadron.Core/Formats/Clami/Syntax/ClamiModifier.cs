namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// The word before the type of a declaration, which selects the scope of the names.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#scopes"/>
public enum ClamiModifier
{
    /// <summary>No word: the view at the top level of a script, else the running call.</summary>
    None,

    /// <summary><c>static</c>: the script or procedure, kept between runs.</summary>
    Static,

    /// <summary><c>public</c>: the global scope, kept when another view is loaded.</summary>
    Public,
}
