namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// How a name is used at one place.
/// </summary>
public enum ClamiUsageKind
{
    /// <summary>The declaration of a variable, parameter or procedure, or the record of an object.</summary>
    Declaration,

    /// <summary>The call of a procedure or function.</summary>
    Call,

    /// <summary>The value is read.</summary>
    Read,

    /// <summary>The value is replaced.</summary>
    Write,

    /// <summary>The value is read and replaced, as by <c>+=</c> or <c>++</c>.</summary>
    ReadWrite,

    /// <summary>The address is taken, by <c>&amp;</c> or by the name of an array without an index or of a
    /// procedure without a call.</summary>
    Address,

    /// <summary>A string literal that equals the name of an object or of a view's file.</summary>
    Text,

    /// <summary>A field of the view file that names an object or a view.</summary>
    Reference,
}
