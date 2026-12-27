namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// The codes of the checks of <see cref="SlbChecker"/>: <c>SLB0nn</c> for the lines of an SLB file, <c>SLB1nn</c>
/// for scripts.
/// </summary>
public static class SlbCodes
{
    /// <summary>Error: a line is longer than its reader takes whole.</summary>
    public const string LineTooLong = "SLB001";

    /// <summary>Error: the file ends before a line the format requires.</summary>
    public const string UnexpectedEnd = "SLB002";

    /// <summary>Warning: a number of a line is missing or is not a number; the field keeps its default.</summary>
    public const string MissingNumber = "SLB003";

    /// <summary>Error: an object's type tag is not registered; the reader stops the object list.</summary>
    public const string UnknownType = "SLB004";

    /// <summary>Warning: the type index does not match the type tag; the reader looks the tag up by name.</summary>
    public const string TypeIndexMismatch = "SLB005";

    /// <summary>Error: a name or file name is longer than its field and is cut.</summary>
    public const string ValueTooLong = "SLB006";

    /// <summary>Error: the first word of a script block is not <c>CODE</c>, <c>FCODE</c> or <c>XCODE</c>.</summary>
    public const string UnknownScriptBlock = "SLB007";

    /// <summary>Error: an <c>FCODE</c> block has no <c>FCSTART</c> or no <c>FCEND</c> line.</summary>
    public const string UnterminatedFCode = "SLB008";

    /// <summary>Error: the line count of a <c>CODE</c> block is below 0 or above 10000.</summary>
    public const string CodeLineCount = "SLB009";

    /// <summary>Error: a text block has no <c>TEND</c> line.</summary>
    public const string UnterminatedText = "SLB010";

    /// <summary>Error: a view reference or an <c>XCODE</c> block names a file that does not exist.</summary>
    public const string FileNotFound = "SLB011";

    /// <summary>Error: a chain of view references comes back to a view, or is nested too deep.</summary>
    public const string ReferenceChain = "SLB012";

    /// <summary>Warning: the file goes on after the overlay line; the reader ignores the rest.</summary>
    public const string TrailingContent = "SLB013";

    /// <summary>Warning: the first word of a line the reader skips or does not check is not the usual one.</summary>
    public const string UnexpectedWord = "SLB014";

    /// <summary>Warning: a path cannot be looked up, because no source has a root folder or is a bundle.</summary>
    public const string NotResolved = "SLB015";

    /// <summary>Error: a count is larger than the reader's table.</summary>
    public const string CountTooLarge = "SLB016";

    /// <summary>Error: a <c>/*</c> comment has no <c>*/</c>.</summary>
    public const string UnterminatedComment = "SLB101";

    /// <summary>Error: a string literal has no closing <c>"</c>.</summary>
    public const string UnterminatedString = "SLB102";

    /// <summary>Error: a string literal is longer than 65535 bytes.</summary>
    public const string StringTooLong = "SLB103";

    /// <summary>Error: a character literal has a form the compiler does not accept.</summary>
    public const string BadCharacter = "SLB104";

    /// <summary>Error: <c>$</c> starts a token; the compiler reserves it.</summary>
    public const string DollarSign = "SLB105";

    /// <summary>Error: a byte that starts no token.</summary>
    public const string UnexpectedCharacter = "SLB106";

    /// <summary>Error: <c>0x</c> without a hexadecimal digit.</summary>
    public const string BadNumber = "SLB107";

    /// <summary>Error: a closing bracket that does not match the open one.</summary>
    public const string UnexpectedBracket = "SLB108";

    /// <summary>Error: an opening bracket that is never closed.</summary>
    public const string UnclosedBracket = "SLB109";

    /// <summary>Warning: a backslash in a string literal that starts no escape; the compiler keeps it.</summary>
    public const string EscapeKept = "SLB110";

    /// <summary>Error: <c>#include</c> without a <c>"</c> or <c>&lt;</c> path, or without its end; preprocessing
    /// stops.</summary>
    public const string MangledInclude = "SLB120";

    /// <summary>Error: an <c>#include</c> path of 200 characters or more; the file is not opened.</summary>
    public const string IncludePathTooLong = "SLB121";

    /// <summary>Error: more than 32 <c>#include</c> directives in one script; the rest are not opened.</summary>
    public const string TooManyIncludes = "SLB122";

    /// <summary>Error: an <c>#include</c> names a file that does not exist.</summary>
    public const string IncludeNotFound = "SLB123";

    /// <summary>Error: an included file includes itself, directly or through others.</summary>
    public const string IncludeCycle = "SLB124";

    /// <summary>Error: a <c>#define</c> has no value on its line.</summary>
    public const string DefineWithoutValue = "SLB125";

    /// <summary>Warning: a <c>//$$INCLUDE:</c> marker of preprocessed code; the game includes the file again.</summary>
    public const string IncludeMarker = "SLB126";

    /// <summary>Warning: a <c>#define</c> or <c>#include</c> inside a comment or a string; the preprocessor acts on
    /// it all the same.</summary>
    public const string DirectiveInText = "SLB127";

    /// <summary>Warning: the key of a <c>/KEY/fallback</c> string is longer than the 98 characters the lookup uses.
    /// </summary>
    public const string KeyTooLong = "SLB130";

    /// <summary>Error: code that is no statement of the script language.</summary>
    public const string SyntaxError = "SLB140";

    /// <summary>Error: a keyword that the engine knows but has no implementation for, such as <c>break</c>.</summary>
    public const string KeywordNotImplemented = "SLB141";

    /// <summary>Error: more arguments, operands or nested statements and expressions than the engine or this checker
    /// takes.</summary>
    public const string LimitExceeded = "SLB142";

    /// <summary>Error: an assignment to, a <c>++</c> or <c>--</c> after, or an <c>&amp;</c> before something that is not
    /// a variable or an element.</summary>
    public const string VariableExpected = "SLB143";

    /// <summary>Error: the engine finds no <c>?</c> for a <c>:</c>.</summary>
    public const string MalformedConditional = "SLB144";

    /// <summary>Error: a string or character literal moves the end of a procedure for the engine.</summary>
    public const string ProcedureEndMoved = "SLB145";

    /// <summary>Error: more than one expression in the third part of a <c>for</c> statement.</summary>
    public const string ForStepList = "SLB146";

    /// <summary>Warning: the engine gives an expression another result than C.</summary>
    public const string DiffersFromC = "SLB150";

    /// <summary>Warning: a <c>++</c> or <c>--</c> before a variable also changes a later variable.</summary>
    public const string IncrementSpreads = "SLB151";

    /// <summary>Warning: a change of a variable in a part of an expression that C would not always evaluate.</summary>
    public const string AlwaysEvaluated = "SLB152";

    /// <summary>Warning: a comma ends the statement that depends on an <c>if</c> or a loop.</summary>
    public const string CommaEndsStatement = "SLB153";

    /// <summary>Warning: the last statement has no <c>;</c>.</summary>
    public const string LastSemicolonMissing = "SLB154";

    /// <summary>Warning: an <c>if</c> without <c>else</c> inside another statement ends the code.</summary>
    public const string OpenIfAtEnd = "SLB155";
}
