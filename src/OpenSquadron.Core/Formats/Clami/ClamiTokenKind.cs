namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// The kind of a <see cref="ClamiToken"/>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#tokens"/>
public enum ClamiTokenKind
{
    /// <summary>A <c>/* */</c> or <c>//</c> comment.</summary>
    Comment,

    /// <summary>A run of <c>A</c>-<c>Z</c>, <c>a</c>-<c>z</c>, <c>0</c>-<c>9</c> and <c>_</c> that does not start with
    /// a digit; keywords included.</summary>
    Identifier,

    /// <summary><c>#define</c>, <c>#proc</c> or an <c>#include</c> the preprocessor left in place.</summary>
    Directive,

    /// <summary>A decimal, octal or hexadecimal number.</summary>
    Number,

    /// <summary>A character literal, <c>'c'</c>.</summary>
    CharacterLiteral,

    /// <summary>A string literal, <c>"..."</c>.</summary>
    StringLiteral,

    /// <summary>An operator, for example <c>+</c>, <c>&lt;&lt;=</c> or <c>&amp;&amp;</c>.</summary>
    Operator,

    /// <summary>One of <c>{ } ( ) [ ] , ;</c>.</summary>
    Punctuation,
}
