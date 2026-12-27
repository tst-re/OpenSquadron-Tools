using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Checks the code of one script: preprocessing, tokens, brackets and statements, and collects its
/// <c>/KEY/fallback</c> string literals.
/// </summary>
internal static class ClamiScript
{
    /// <summary>
    /// The most characters of a key that the text lookup uses.
    /// </summary>
    public const int MaxKeyLength = 98;

    /// <summary>
    /// Checks a script.
    /// </summary>
    /// <param name="text">The code with its origins; it is preprocessed in place.</param>
    /// <param name="files">The files <c>#include</c> paths are looked up in, or null.</param>
    /// <param name="diagnostics">Receives the problems found.</param>
    /// <param name="keyed">Receives the <c>/KEY/fallback</c> string literals.</param>
    /// <param name="isComplete">Whether the whole code was read; the statements of code that is cut are not checked.
    /// </param>
    /// <returns>The syntax tree of the script. Problems of its statements are reported only when its brackets match.
    /// </returns>
    public static ClamiSyntaxTree Check(
        ClamiText text,
        BundleFileSet? files,
        List<SlbDiagnostic> diagnostics,
        List<SlbKeyedString> keyed,
        bool isComplete = true)
    {
        ClamiPreprocessor.Run(text, files, diagnostics);
        byte[] code = [.. text.Code];
        var issues = new List<ClamiIssue>();
        List<ClamiToken> tokens = ClamiLexer.Tokenize(code, issues);
        foreach (ClamiIssue issue in issues)
        {
            diagnostics.Add(text.Diagnostic(issue.Severity, issue.Code, issue.Offset, issue.Message));
        }

        bool matched = CheckBrackets(text, code, tokens, diagnostics);
        var syntaxIssues = new List<ClamiIssue>();
        ClamiSyntaxTree tree = ClamiParser.Parse(text, code, tokens, issues, syntaxIssues);
        if (matched && isComplete)
        {
            foreach (ClamiIssue issue in syntaxIssues)
            {
                diagnostics.Add(text.Diagnostic(issue.Severity, issue.Code, issue.Offset, issue.Message));
            }
        }

        foreach (ClamiToken token in tokens.Where(t => t.Kind == ClamiTokenKind.StringLiteral && t.Length >= 2))
        {
            byte[] value = ClamiString.Decode(code.AsSpan(token.Start + 1, token.Length - 2));
            if (KeyedText.Parse(value, (byte)'/') is { Key: string key } split)
            {
                keyed.Add(new SlbKeyedString(key, split.Default, true, text.Location(token.Start)));
                if (key.Length > MaxKeyLength)
                {
                    diagnostics.Add(text.Diagnostic(
                        SlbSeverity.Warning,
                        SlbCodes.KeyTooLong,
                        token.Start,
                        $"The key is {key.Length} characters long; the text lookup uses the first {MaxKeyLength}."));
                }
            }
        }

        return tree;
    }

    /// <summary>
    /// Reports the first bracket that does not match: a closing one without its opening one, or an opening one that
    /// is never closed.
    /// </summary>
    /// <returns>Whether all brackets match.</returns>
    private static bool CheckBrackets(
        ClamiText text, byte[] code, List<ClamiToken> tokens, List<SlbDiagnostic> diagnostics)
    {
        var open = new Stack<int>();
        foreach (ClamiToken token in tokens.Where(t => t.Kind == ClamiTokenKind.Punctuation))
        {
            byte b = code[token.Start];
            if (b is (byte)'{' or (byte)'(' or (byte)'[')
            {
                open.Push(token.Start);
                continue;
            }

            byte wanted = b switch
            {
                (byte)'}' => (byte)'{',
                (byte)')' => (byte)'(',
                (byte)']' => (byte)'[',
                _ => 0,
            };
            if (wanted == 0)
            {
                continue;
            }

            if (open.Count == 0)
            {
                diagnostics.Add(text.Diagnostic(
                    SlbSeverity.Error,
                    SlbCodes.UnexpectedBracket,
                    token.Start,
                    $"The '{(char)b}' has no '{(char)wanted}' before it."));
                return false;
            }

            if (code[open.Peek()] != wanted)
            {
                diagnostics.Add(text.Diagnostic(
                    SlbSeverity.Error,
                    SlbCodes.UnexpectedBracket,
                    token.Start,
                    $"The '{(char)b}' does not close the '{(char)code[open.Peek()]}' at " +
                    $"{text.Location(open.Peek())}."));
                return false;
            }

            open.Pop();
        }

        if (open.Count > 0)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.UnclosedBracket,
                open.Peek(),
                $"The '{(char)code[open.Peek()]}' is never closed."));
            return false;
        }

        return true;
    }
}
