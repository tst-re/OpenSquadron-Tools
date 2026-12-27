namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// What a token is in its script. Every token has exactly one role, given by its place in the syntax.
/// </summary>
/// <remarks>
/// A word is a keyword or a type only where a statement or a type starts: <c>string</c> is a type in
/// <c>string s;</c> and a <see cref="NameUse"/> in <c>x = string;</c>.
/// </remarks>
public enum ClamiTokenRole
{
    /// <summary>Not parsed: the rest of a statement with an error, or an <c>#include</c> that is not resolved. The
    /// tokens before the error keep their roles.</summary>
    Unparsed,

    /// <summary>A comment, the markers of an included file among them.</summary>
    Comment,

    /// <summary>A keyword of a statement, for example <c>if</c>, or <c>static</c> and <c>public</c>.</summary>
    Keyword,

    /// <summary>The type of a declaration or parameter; <c>#define</c> is one too.</summary>
    Type,

    /// <summary>The name of a variable in its declaration.</summary>
    VariableDeclaration,

    /// <summary>The name of a parameter in its declaration.</summary>
    ParameterDeclaration,

    /// <summary>The name of a procedure in its definition.</summary>
    ProcedureDeclaration,

    /// <summary>The name of a called procedure or builtin function.</summary>
    Call,

    /// <summary>The name of a variable or constant in an expression.</summary>
    NameUse,

    /// <summary>A number, character literal or string literal.</summary>
    Literal,

    /// <summary>An operator, the <c>=</c> of a declaration included.</summary>
    Operator,

    /// <summary>A bracket, comma or semicolon.</summary>
    Punctuation,
}
