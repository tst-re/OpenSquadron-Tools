namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// Where a name declared by a script is known.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#scopes"/>
public enum ClamiScope
{
    /// <summary>The name is not declared by a script.</summary>
    None,

    /// <summary>One run of a script or one call of a procedure.</summary>
    Local,

    /// <summary>
    /// A script, or a procedure and all its calls (<c>static</c>). Also a procedure that is defined inside another one:
    /// it belongs to the script or procedure around the outer one.
    /// </summary>
    Static,

    /// <summary>All scripts of a view and its layers.</summary>
    View,

    /// <summary>All views (<c>public</c>).</summary>
    Public,
}
