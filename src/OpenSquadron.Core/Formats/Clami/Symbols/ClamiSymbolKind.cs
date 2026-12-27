namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// What a name stands for.
/// </summary>
public enum ClamiSymbolKind
{
    /// <summary>A builtin function of the game.</summary>
    Function,

    /// <summary>A constant of the game.</summary>
    Constant,

    /// <summary>A procedure of the scripts.</summary>
    Procedure,

    /// <summary>A variable, a <c>#define</c> included.</summary>
    Variable,

    /// <summary>A parameter of a procedure.</summary>
    Parameter,

    /// <summary>An object of a view, which scripts name in strings.</summary>
    ViewObject,

    /// <summary>A view, named by its file.</summary>
    View,

    /// <summary>A name that the game does not find in the views listed; a script that reaches it ends there.</summary>
    Unknown,
}
