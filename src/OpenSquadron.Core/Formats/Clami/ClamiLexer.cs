using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Splits CLAMI code into tokens by the lexical rules of the format document and reports what the compiler would
/// reject.
/// </summary>
/// <remarks>
/// The engine has no separate lexer: <c>script_GetNextToken_51A398</c>, <c>script_ParseIdentifier_51A841</c> and
/// <c>script_EvalExpression_51ADF5</c> read the tokens their context expects. This lexer applies the rules of every
/// token kind everywhere, so it finds the problems that no context accepts.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#tokens"/>
public static class ClamiLexer
{
    /// <summary>
    /// The longest string literal: the compiler stores its length in 16 bits.
    /// </summary>
    public const int MaxStringLength = 0xFFFF;

    private static readonly string[] Operators =
    [
        "<<=", ">>=",
        "!=", "&&", "++", "--", "<=", "<<", "==", ">=", ">>", "||",
        "%=", "&=", "*=", "+=", "-=", "/=", "^=", "|=",
        "!", "%", "&", "*", "+", "-", "/", ":", "<", "=", ">", "?", "^", "|", "~",
    ];

    private static readonly string[] Directives = ["#define", "#proc", "#include"];

    /// <summary>
    /// Splits code into tokens.
    /// </summary>
    /// <param name="code">The code, after preprocessing.</param>
    /// <param name="issues">Receives the problems found.</param>
    /// <returns>The tokens in order; blanks are left out, comments are kept.</returns>
    public static List<ClamiToken> Tokenize(ReadOnlySpan<byte> code, List<ClamiIssue> issues)
    {
        var tokens = new List<ClamiToken>();
        int i = 0;
        while (i < code.Length)
        {
            byte b = code[i];
            if (b <= 0x20)
            {
                ++i;
                continue;
            }

            int start = i;
            ClamiTokenKind kind;
            if (b == '/' && i + 1 < code.Length && code[i + 1] == '*')
            {
                int end = code[(i + 2)..].IndexOf("*/"u8);
                if (end < 0)
                {
                    issues.Add(Error(SlbCodes.UnterminatedComment, i, "The comment has no closing */."));
                    tokens.Add(new ClamiToken(ClamiTokenKind.Comment, i, code.Length - i));
                    break;
                }

                i += end + 4;
                kind = ClamiTokenKind.Comment;
            }
            else if (b == '/' && i + 1 < code.Length && code[i + 1] == '/')
            {
                while (i < code.Length && code[i] is not ((byte)'\r' or (byte)'\n' or 0))
                {
                    ++i;
                }

                kind = ClamiTokenKind.Comment;
            }
            else if (b == '"')
            {
                int end = code[(i + 1)..].IndexOfAny((byte)'"', (byte)0);
                if (end < 0 || code[i + 1 + end] == 0)
                {
                    issues.Add(Error(SlbCodes.UnterminatedString, i, "The string has no closing \"."));
                    tokens.Add(new ClamiToken(ClamiTokenKind.StringLiteral, i, code.Length - i));
                    break;
                }

                if (end > MaxStringLength)
                {
                    issues.Add(Error(
                        SlbCodes.StringTooLong,
                        i,
                        $"The string is {end} bytes long; the compiler stores at most {MaxStringLength}."));
                }

                var kept = new List<int>();
                ClamiString.Decode(code.Slice(i + 1, end), kept);
                foreach (int offset in kept)
                {
                    issues.Add(new ClamiIssue(
                        SlbSeverity.Warning,
                        SlbCodes.EscapeKept,
                        i + 1 + offset,
                        "This backslash starts no escape; the compiler keeps it as written."));
                }

                i += end + 2;
                kind = ClamiTokenKind.StringLiteral;
            }
            else if (b == '\'')
            {
                int length = CharacterLength(code[i..]);
                if (length == 0)
                {
                    issues.Add(Error(
                        SlbCodes.BadCharacter,
                        i,
                        "The character literal is not 'c', '\\\\', '\\n', '\\r', '\\t' or '\\ooo' (first digit 0-2)."));
                    int close = code.Slice(i + 1, Math.Min(6, code.Length - i - 1)).IndexOf((byte)'\'');
                    length = close < 0 ? 1 : close + 2;
                }

                i += length;
                kind = ClamiTokenKind.CharacterLiteral;
            }
            else if (IsDigit(b))
            {
                if (b == '0' && i + 1 < code.Length && code[i + 1] == 'x')
                {
                    i += 2;
                    if (i >= code.Length || !IsHexDigit(code[i]))
                    {
                        issues.Add(Error(SlbCodes.BadNumber, start, "0x is not followed by a hexadecimal digit."));
                    }

                    while (i < code.Length && IsHexDigit(code[i]))
                    {
                        ++i;
                    }
                }
                else
                {
                    while (i < code.Length && IsDigit(code[i]))
                    {
                        ++i;
                    }
                }

                kind = ClamiTokenKind.Number;
            }
            else if (IsNameByte(b))
            {
                while (i < code.Length && IsNameByte(code[i]))
                {
                    ++i;
                }

                kind = ClamiTokenKind.Identifier;
            }
            else if (b == '#' && Match(code[i..], Directives) is string directive)
            {
                i += directive.Length;
                kind = ClamiTokenKind.Directive;
            }
            else if (b is (byte)'{' or (byte)'}' or (byte)'(' or (byte)')' or (byte)'[' or (byte)']' or (byte)','
                or (byte)';')
            {
                ++i;
                kind = ClamiTokenKind.Punctuation;
            }
            else if (Match(code[i..], Operators) is string op)
            {
                i += op.Length;
                kind = ClamiTokenKind.Operator;
            }
            else
            {
                issues.Add(b == '$'
                    ? Error(SlbCodes.DollarSign, i, "$ cannot start a token; the compiler marks compiled code with it.")
                    : Error(SlbCodes.UnexpectedCharacter, i, $"The byte 0x{b:X2} ('{(char)b}') starts no token."));
                ++i;
                continue;
            }

            tokens.Add(new ClamiToken(kind, start, i - start));
        }

        return tokens;
    }

    /// <summary>
    /// Returns the length of the character literal at the start of <paramref name="code"/>, or 0 when the compiler
    /// does not accept it.
    /// </summary>
    private static int CharacterLength(ReadOnlySpan<byte> code)
    {
        if (code.Length >= 3 && code[2] == '\'')
        {
            return 3;
        }

        if (code.Length >= 4 && code[1] == '\\' && code[3] == '\'')
        {
            return code[2] is (byte)'\\' or (byte)'n' or (byte)'r' or (byte)'t' ? 4 : 0;
        }

        if (code.Length >= 6 && code[1] == '\\' && code[5] == '\'' && code[2] is >= (byte)'0' and <= (byte)'2')
        {
            return 6;
        }

        return 0;
    }

    private static string? Match(ReadOnlySpan<byte> code, string[] candidates)
    {
        foreach (string candidate in candidates)
        {
            if (code.Length >= candidate.Length && IsPrefix(code, candidate)
                && (candidate[0] != '#' || code.Length == candidate.Length || !IsNameByte(code[candidate.Length])))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsPrefix(ReadOnlySpan<byte> code, string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (code[i] != text[i])
            {
                return false;
            }
        }

        return true;
    }

    private static ClamiIssue Error(string code, int offset, string message) =>
        new(SlbSeverity.Error, code, offset, message);

    private static bool IsDigit(byte b) => b is >= (byte)'0' and <= (byte)'9';

    private static bool IsHexDigit(byte b) =>
        b is >= (byte)'0' and <= (byte)'9' or >= (byte)'a' and <= (byte)'f' or >= (byte)'A' and <= (byte)'F';

    private static bool IsNameByte(byte b) =>
        b is >= (byte)'a' and <= (byte)'z' or >= (byte)'A' and <= (byte)'Z' or >= (byte)'0' and <= (byte)'9'
            or (byte)'_';
}
