using System.Text;
using OpenSquadron.Core.Formats.Clami;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami;

/// <summary>
/// <see cref="ClamiLexer"/>: the token kinds and the forms the compiler rejects.
/// </summary>
public class ClamiLexerTests
{
    private static (List<(ClamiTokenKind Kind, string Text)> Tokens, List<ClamiIssue> Issues) Lex(string code)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(code);
        var issues = new List<ClamiIssue>();
        List<ClamiToken> tokens = ClamiLexer.Tokenize(bytes, issues);
        return ([.. tokens.Select(t => (t.Kind, code.Substring(t.Start, t.Length)))], issues);
    }

    [Fact]
    public void Code_is_split_into_tokens()
    {
        (List<(ClamiTokenKind, string)> tokens, List<ClamiIssue> issues) =
            Lex("#define MAX=10;\r\nlong x[2]; /* c */ x[0] <<= 0x1F + 017 + 'a'; // end\r\nputs(\"s\");");

        Assert.Empty(issues);
        Assert.Equal(
            [
                (ClamiTokenKind.Directive, "#define"), (ClamiTokenKind.Identifier, "MAX"),
                (ClamiTokenKind.Operator, "="), (ClamiTokenKind.Number, "10"), (ClamiTokenKind.Punctuation, ";"),
                (ClamiTokenKind.Identifier, "long"), (ClamiTokenKind.Identifier, "x"),
                (ClamiTokenKind.Punctuation, "["), (ClamiTokenKind.Number, "2"), (ClamiTokenKind.Punctuation, "]"),
                (ClamiTokenKind.Punctuation, ";"), (ClamiTokenKind.Comment, "/* c */"),
                (ClamiTokenKind.Identifier, "x"), (ClamiTokenKind.Punctuation, "["), (ClamiTokenKind.Number, "0"),
                (ClamiTokenKind.Punctuation, "]"), (ClamiTokenKind.Operator, "<<="),
                (ClamiTokenKind.Number, "0x1F"), (ClamiTokenKind.Operator, "+"), (ClamiTokenKind.Number, "017"),
                (ClamiTokenKind.Operator, "+"), (ClamiTokenKind.CharacterLiteral, "'a'"),
                (ClamiTokenKind.Punctuation, ";"), (ClamiTokenKind.Comment, "// end"),
                (ClamiTokenKind.Identifier, "puts"), (ClamiTokenKind.Punctuation, "("),
                (ClamiTokenKind.StringLiteral, "\"s\""), (ClamiTokenKind.Punctuation, ")"),
                (ClamiTokenKind.Punctuation, ";"),
            ],
            tokens);
    }

    [Theory]
    [InlineData("a != b && c || !d", new[] { "!=", "&&", "||", "!" })]
    [InlineData("a >>= 1; b %= 2; c ^= d ? e : f", new[] { ">>=", "%=", "^=", "?", ":" })]
    [InlineData("i++ - --j", new[] { "++", "-", "--" })]
    public void Operators_take_the_longest_match(string code, string[] operators)
    {
        Assert.Equal(operators, Lex(code).Tokens.Where(t => t.Kind == ClamiTokenKind.Operator).Select(t => t.Text));
    }

    [Theory]
    [InlineData("'x'")]
    [InlineData("'\\'")]
    [InlineData("'''")]
    [InlineData("'\\\\'")]
    [InlineData("'\\n'")]
    [InlineData("'\\t'")]
    [InlineData("'\\101'")]
    [InlineData("'\\2zz'")]
    public void Accepted_character_literals_are_one_token(string literal)
    {
        (List<(ClamiTokenKind Kind, string Text)> tokens, List<ClamiIssue> issues) = Lex(literal);

        Assert.Empty(issues);
        Assert.Equal((ClamiTokenKind.CharacterLiteral, literal), Assert.Single(tokens));
    }

    [Theory]
    [InlineData("'\\q'")]
    [InlineData("'\\301'")]
    [InlineData("'ab'")]
    [InlineData("'")]
    public void Rejected_character_literals_are_reported(string literal)
    {
        Assert.Equal(SlbCodes.BadCharacter, Assert.Single(Lex(literal + " x").Issues).Code);
    }

    [Fact]
    public void Unterminated_comment_is_reported()
    {
        ClamiIssue issue = Assert.Single(Lex("x; /* open").Issues);

        Assert.Equal((SlbCodes.UnterminatedComment, 3), (issue.Code, issue.Offset));
    }

    [Fact]
    public void Line_comment_ends_at_a_carriage_return()
    {
        Assert.Equal(
            (ClamiTokenKind.Identifier, "y"),
            Lex("// note\ry").Tokens[^1]);
    }

    [Fact]
    public void String_may_run_over_lines()
    {
        (List<(ClamiTokenKind Kind, string Text)> tokens, List<ClamiIssue> issues) = Lex("\"one\r\ntwo\"");

        Assert.Empty(issues);
        Assert.Equal(ClamiTokenKind.StringLiteral, Assert.Single(tokens).Kind);
    }

    [Theory]
    [InlineData("s = \"open;")]
    [InlineData("s = \"open\0\";")]
    public void Unterminated_string_is_reported(string code)
    {
        Assert.Equal(SlbCodes.UnterminatedString, Assert.Single(Lex(code).Issues).Code);
    }

    [Fact]
    public void String_longer_than_the_compiler_stores_is_reported()
    {
        Assert.Equal(
            SlbCodes.StringTooLong,
            Assert.Single(Lex("\"" + new string('s', ClamiLexer.MaxStringLength + 1) + "\"").Issues).Code);
        Assert.Empty(Lex("\"" + new string('s', ClamiLexer.MaxStringLength) + "\"").Issues);
    }

    [Theory]
    [InlineData("\"a\\qb\"", 2)]
    [InlineData("\"end\\\"", 4)]
    [InlineData("\"\\1x\"", 1)]
    public void Kept_backslash_is_a_warning(string code, int offset)
    {
        ClamiIssue issue = Assert.Single(Lex(code).Issues);

        Assert.Equal((SlbSeverity.Warning, SlbCodes.EscapeKept, offset), (issue.Severity, issue.Code, issue.Offset));
    }

    [Fact]
    public void Hexadecimal_number_needs_a_digit()
    {
        Assert.Equal(SlbCodes.BadNumber, Assert.Single(Lex("x = 0x;").Issues).Code);
    }

    [Fact]
    public void Number_followed_by_letters_is_two_tokens()
    {
        Assert.Equal(
            [(ClamiTokenKind.Number, "0"), (ClamiTokenKind.Identifier, "X1F")],
            Lex("0X1F").Tokens);
    }

    [Fact]
    public void Dollar_is_reported()
    {
        Assert.Equal(SlbCodes.DollarSign, Assert.Single(Lex("x = $y;").Issues).Code);
    }

    [Theory]
    [InlineData("x = 1.5;", '.')]
    [InlineData("a @ b", '@')]
    [InlineData("#includex", '#')]
    [InlineData("caf\u00e9", '\u00e9')]
    public void Byte_that_starts_no_token_is_reported(string code, char wrong)
    {
        ClamiIssue issue = Assert.Single(Lex(code).Issues);

        Assert.Equal((SlbCodes.UnexpectedCharacter, code.IndexOf(wrong, StringComparison.Ordinal)),
            (issue.Code, issue.Offset));
    }

    [Fact]
    public void Control_bytes_are_blanks()
    {
        (List<(ClamiTokenKind Kind, string Text)> tokens, List<ClamiIssue> issues) = Lex("a\u001Ab\u0001");

        Assert.Empty(issues);
        Assert.Equal(2, tokens.Count);
    }
}
