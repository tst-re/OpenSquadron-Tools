using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Rewrites code as <c>script_FinalizeCode_50F5D2</c> does before it is compiled, and reports the directives it
/// cannot carry out.
/// </summary>
/// <remarks>
/// <para>
/// The code is scanned as plain text, so directives inside comments and strings count too. <c>#define NAME value</c>
/// becomes <c>#define NAME=value;</c>: the first blank after the name becomes <c>=</c> and the LF that ends the line
/// becomes <c>;</c>. <c>#include "path"</c> or <c>#include &lt;path&gt;</c> inserts the file:
/// <c>//$$INCLUDE:</c> before the directive, CR LF after it, the file with NUL bytes as spaces, then
/// <c>//$$ENDINC</c> and CR LF. The inserted file is scanned too.
/// </para>
/// <para>
/// Two rules are the checker's own: an include that would insert a file into itself (directly or through others) is
/// reported and not inserted, where the engine inserts it again until it reaches 32 includes; and the
/// <c>#include</c> after a <c>//$$INCLUDE:</c> marker already in the code is reported and not inserted, where the
/// engine inserts the file a second time.
/// </para>
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#preprocessor"/>
internal static class ClamiPreprocessor
{
    /// <summary>
    /// The most includes the engine expands in one script (<c>SCRIPT_MAX_INCLUDES</c>).
    /// </summary>
    public const int MaxIncludes = 32;

    /// <summary>
    /// The size of the engine's buffer for an include path; a path must be shorter.
    /// </summary>
    public const int PathBufferSize = 200;

    private static readonly byte[] Define = "#define"u8.ToArray();
    private static readonly byte[] Include = "#include"u8.ToArray();
    private static readonly byte[] Marker = "//$$INCLUDE:"u8.ToArray();
    private static readonly byte[] EndMarker = "//$$ENDINC\r\n"u8.ToArray();

    /// <summary>
    /// Preprocesses the code in place.
    /// </summary>
    /// <param name="text">The code; its first file is the script's own.</param>
    /// <param name="files">The files an <c>#include</c> is looked up in; null or without names when paths cannot be
    /// looked up.</param>
    /// <param name="diagnostics">Receives the problems found.</param>
    public static void Run(ClamiText text, BundleFileSet? files, List<SlbDiagnostic> diagnostics)
    {
        List<byte> code = text.Code;
        FlagDirectivesInText(text, 0, code.Count, diagnostics);
        int includeCount = 0;
        for (int i = 0; i < code.Count; i++)
        {
            if (code[i] == '/' && At(code, i, Marker))
            {
                diagnostics.Add(text.Diagnostic(
                    SlbSeverity.Warning,
                    SlbCodes.IncludeMarker,
                    i,
                    "The code holds the //$$INCLUDE: marker of preprocessed code; the game includes the file again."));
                while (i < code.Count && code[i] != '\n')
                {
                    ++i;
                }

                continue;
            }

            if (code[i] != '#')
            {
                continue;
            }

            if (At(code, i, Define))
            {
                i = RewriteDefine(text, i, diagnostics);
                if (i >= code.Count)
                {
                    break;
                }
            }
            else if (At(code, i, Include))
            {
                int next = ExpandInclude(text, i, files, ref includeCount, diagnostics);
                if (next < 0)
                {
                    return;
                }

                i = next;
            }
        }
    }

    private static int RewriteDefine(ClamiText text, int directive, List<SlbDiagnostic> diagnostics)
    {
        List<byte> code = text.Code;
        int i = directive + Define.Length;
        while (i < code.Count && code[i] is (byte)' ' or (byte)'\t')
        {
            ++i;
        }

        int nameStart = i;
        while (i < code.Count && code[i] is not ((byte)' ' or (byte)'\t' or 0))
        {
            ++i;
        }

        bool nameCrossesLine = code.Skip(nameStart).Take(i - nameStart).Any(b => b is (byte)'\r' or (byte)'\n');
        if (i < code.Count)
        {
            code[i++] = (byte)'=';
        }

        int valueStart = i;
        while (i < code.Count && code[i] != '\n')
        {
            ++i;
        }

        bool hasValue = code.Skip(valueStart).Take(i - valueStart).Any(b => b > 0x20);
        if (i < code.Count)
        {
            code[i] = (byte)';';
        }

        if (nameStart == i || nameCrossesLine || !hasValue)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.DefineWithoutValue,
                directive,
                "The #define has no name and value on its line; the preprocessor joins it with the following text."));
        }

        return i;
    }

    /// <returns>The offset the scan goes on after, or -1 when preprocessing stops.</returns>
    private static int ExpandInclude(
        ClamiText text, int directive, BundleFileSet? files, ref int includeCount, List<SlbDiagnostic> diagnostics)
    {
        List<byte> code = text.Code;
        int i = directive + Include.Length;
        while (i < code.Count && code[i] is > 0 and <= 0x20)
        {
            ++i;
        }

        byte open = i < code.Count ? code[i] : (byte)0;
        if (open is not ((byte)'"' or (byte)'<'))
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.MangledInclude,
                directive,
                "The #include is not followed by \"path\" or <path>; the preprocessor stops here."));
            return -1;
        }

        byte close = open == '"' ? (byte)'"' : (byte)'>';
        int pathStart = ++i;
        while (i < code.Count && code[i] != 0 && code[i] != close)
        {
            ++i;
        }

        int pathEnd = i;
        if (pathEnd <= pathStart || pathEnd >= code.Count || code[pathEnd] == 0)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.MangledInclude,
                directive,
                $"The #include path is empty or has no closing {(char)close}; the preprocessor stops here."));
            return -1;
        }

        if (pathEnd - pathStart >= PathBufferSize)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.IncludePathTooLong,
                directive,
                $"The #include path is {pathEnd - pathStart} characters long; the game opens none of " +
                $"{PathBufferSize} or more."));
            return pathEnd;
        }

        if (includeCount >= MaxIncludes)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.TooManyIncludes,
                directive,
                $"The script has more than {MaxIncludes} #include directives; the game opens no more."));
            return pathEnd;
        }

        ++includeCount;
        string path = Unescape(code.GetRange(pathStart, pathEnd - pathStart));
        if (files is null || !files.HasNames)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Warning,
                SlbCodes.NotResolved,
                directive,
                $"The include file '{path}' is not looked up: no source gives the game's paths (see --root)."));
            return pathEnd;
        }

        GameFile? file = files.Find(path);
        if (file is null)
        {
            diagnostics.Add(text.Diagnostic(
                SlbSeverity.Error,
                SlbCodes.IncludeNotFound,
                directive,
                $"The include file '{path}' ({BundleFileSet.ToEntryName(path)}) does not exist."));
            return pathEnd;
        }

        for (int from = text.Origins[directive].File; from >= 0; from = text.Files[from].Parent)
        {
            if (text.Files[from].Name is string name && name == file.Name)
            {
                diagnostics.Add(text.Diagnostic(
                    SlbSeverity.Error,
                    SlbCodes.IncludeCycle,
                    directive,
                    $"The include file '{path}' includes itself, directly or through other files."));
                return pathEnd;
            }
        }

        byte[] bytes = file.Read();
        for (int b = 0; b < bytes.Length; b++)
        {
            if (bytes[b] == 0)
            {
                bytes[b] = (byte)' ';
            }
        }

        ClamiOrigin at = text.Origins[directive];
        int index = text.AddFile(new ClamiSourceFile(
            file.DisplayPath, file.Name, at.File, text.Location(directive)));
        List<ClamiOrigin> fileOrigins = ClamiText.OriginsOf(bytes, index);

        var inserted = new List<byte>(bytes.Length + 14);
        inserted.AddRange("\r\n"u8.ToArray());
        inserted.AddRange(bytes);
        inserted.AddRange(EndMarker);
        var insertedOrigins = new List<ClamiOrigin>(inserted.Count) { at, at };
        insertedOrigins.AddRange(fileOrigins);
        insertedOrigins.AddRange(Enumerable.Repeat(at, EndMarker.Length));
        code.InsertRange(pathEnd + 1, inserted);
        text.Origins.InsertRange(pathEnd + 1, insertedOrigins);
        code.InsertRange(directive, Marker);
        text.Origins.InsertRange(directive, Enumerable.Repeat(at, Marker.Length));

        int fileStart = pathEnd + Marker.Length + 3;
        FlagDirectivesInText(text, fileStart, bytes.Length, diagnostics);
        return fileStart - 1;
    }

    /// <summary>
    /// Reports the directives that stand in a comment or a string literal of a part of the code.
    /// </summary>
    private static void FlagDirectivesInText(ClamiText text, int start, int length, List<SlbDiagnostic> diagnostics)
    {
        byte[] part = [.. text.Code.GetRange(start, length)];
        foreach (ClamiToken token in ClamiLexer.Tokenize(part, []))
        {
            if (token.Kind is not (ClamiTokenKind.Comment or ClamiTokenKind.StringLiteral)
                || part.AsSpan(token.Start).StartsWith(Marker))
            {
                continue;
            }

            ReadOnlySpan<byte> span = part.AsSpan(token.Start, token.Length);
            for (int i = span.IndexOf((byte)'#'); i >= 0; i = NextHash(span, i))
            {
                if (span[i..].StartsWith(Define) || span[i..].StartsWith(Include))
                {
                    diagnostics.Add(text.Diagnostic(
                        SlbSeverity.Warning,
                        SlbCodes.DirectiveInText,
                        start + token.Start + i,
                        $"This {(span[i..].StartsWith(Define) ? "#define" : "#include")} is inside a " +
                        $"{(token.Kind == ClamiTokenKind.Comment ? "comment" : "string")}; the preprocessor carries " +
                        "it out all the same."));
                }
            }
        }
    }

    private static int NextHash(ReadOnlySpan<byte> span, int i)
    {
        int next = span[(i + 1)..].IndexOf((byte)'#');
        return next < 0 ? -1 : i + 1 + next;
    }

    private static bool At(List<byte> code, int offset, byte[] text)
    {
        if (offset + text.Length > code.Count)
        {
            return false;
        }

        for (int i = 0; i < text.Length; i++)
        {
            if (code[offset + i] != text[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Reads an include path as the engine copies it: a backslash followed by another one is dropped.
    /// </summary>
    private static string Unescape(List<byte> path)
    {
        var bytes = new List<byte>(path.Count);
        for (int i = 0; i < path.Count; i++)
        {
            if (path[i] != '\\' || i + 1 >= path.Count || path[i + 1] != '\\')
            {
                bytes.Add(path[i]);
            }
        }

        return Windows1252.Decode([.. bytes]);
    }
}
