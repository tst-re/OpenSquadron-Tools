using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Checks the code of one script: preprocessing, tokens and brackets, and collects its <c>/KEY/fallback</c> string
/// literals.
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
    public static void Check(
        ClamiText text, BundleFileSet? files, List<SlbDiagnostic> diagnostics, List<SlbKeyedString> keyed)
    {
        ClamiPreprocessor.Run(text, files, diagnostics);
        byte[] code = [.. text.Code];
        var issues = new List<ClamiIssue>();
        List<ClamiToken> tokens = ClamiLexer.Tokenize(code, issues);
        foreach (ClamiIssue issue in issues)
        {
            diagnostics.Add(text.Diagnostic(issue.Severity, issue.Code, issue.Offset, issue.Message));
        }

        CheckBrackets(text, code, tokens, diagnostics);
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
    }

    /// <summary>
    /// Reports the first bracket that does not match: a closing one without its opening one, or an opening one that
    /// is never closed.
    /// </summary>
    private static void CheckBrackets(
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
                return;
            }

            if (code[open.Peek()] != wanted)
            {
                diagnostics.Add(text.Diagnostic(
                    SlbSeverity.Error,
                    SlbCodes.UnexpectedBracket,
                    token.Start,
                    $"The '{(char)b}' does not close the '{(char)code[open.Peek()]}' at " +
                    $"{text.Location(open.Peek())}."));
                return;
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
        }
    }
}
