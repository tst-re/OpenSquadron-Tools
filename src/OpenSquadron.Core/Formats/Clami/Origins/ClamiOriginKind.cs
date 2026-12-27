namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// The kind of source a value comes from.
/// </summary>
public enum ClamiOriginKind
{
    /// <summary>A number or character in a script.</summary>
    Number,

    /// <summary>A builtin constant of the game.</summary>
    Constant,

    /// <summary>A string literal.</summary>
    Text,

    /// <summary>A text that a script puts together, by <c>sprintf</c> or <c>strcat</c>.</summary>
    ComposedText,

    /// <summary>The position or size of an object, or the part of an image it shows.</summary>
    ObjectBounds,

    /// <summary>The position of the mouse.</summary>
    Mouse,

    /// <summary>Another builtin function of the game: settings, objects, files, input and so on.</summary>
    Game,

    /// <summary>The address of a variable or procedure.</summary>
    Address,

    /// <summary>Nothing: no script sets the variable.</summary>
    NotSet,

    /// <summary>Nothing: no script calls the procedure with the parameter.</summary>
    NotCalled,

    /// <summary>A source that is not known: a name declared nowhere, a missing argument, the result of a procedure that
    /// can end without <c>return</c>, memory at a number, an address stored through a pointer, or a value that depends
    /// only on itself.</summary>
    Unknown,
}
