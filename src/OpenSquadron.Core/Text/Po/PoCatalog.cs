using System.Globalization;
using System.Text;

namespace OpenSquadron.Core.Text.Po;

/// <summary>
/// A gettext PO file: a header and a list of messages.
/// </summary>
/// <remarks>
/// Supports what the translation files of the tools use: contexts, comments, references, flags, and strings in
/// UTF-8 with C escapes. Plural forms are refused; obsolete messages (<c>#~</c>) and previous strings (<c>#|</c>)
/// are skipped when reading.
/// </remarks>
/// <seealso href="https://www.gnu.org/software/gettext/manual/html_node/PO-Files.html"/>
public sealed class PoCatalog
{
    /// <summary>
    /// Gets the header fields, in order, for example <c>Language</c> and <c>Content-Type</c>.
    /// </summary>
    public List<KeyValuePair<string, string>> Header { get; } = [];

    /// <summary>
    /// Gets the messages, in order.
    /// </summary>
    public List<PoEntry> Entries { get; } = [];

    /// <summary>
    /// Gets a header field.
    /// </summary>
    /// <param name="name">The field name, case ignored.</param>
    /// <returns>The value, or null when the header has no such field.</returns>
    public string? GetHeader(string name) =>
        Header.FirstOrDefault(f => string.Equals(f.Key, name, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>
    /// Writes the file as UTF-8 text with LF line ends.
    /// </summary>
    /// <returns>The text of the file.</returns>
    public string Write()
    {
        var text = new StringBuilder();
        var header = new PoEntry
        {
            Translation = string.Concat(Header.Select(f => $"{f.Key}: {f.Value}\n")),
        };
        WriteEntry(text, header);
        foreach (PoEntry entry in Entries)
        {
            text.Append('\n');
            WriteEntry(text, entry);
        }

        return text.ToString();
    }

    /// <summary>
    /// Reads a PO file.
    /// </summary>
    /// <param name="text">The text of the file.</param>
    /// <param name="source">The file's name, for error messages.</param>
    /// <returns>The catalog.</returns>
    /// <exception cref="InvalidDataException">The text is not a valid PO file, or uses plural forms.</exception>
    public static PoCatalog Read(string text, string source)
    {
        var catalog = new PoCatalog();
        var entries = new List<PoEntry>();
        PoEntry? entry = null;
        string? field = null;
        bool hasId = false;
        bool hasTranslation = false;
        string[] lines = text.TrimStart('﻿').Split('\n');

        void Finish(int line)
        {
            if (entry is null)
            {
                return;
            }

            if (!hasId || !hasTranslation)
            {
                throw new InvalidDataException($"{source}:{line}: a message needs msgid and msgstr.");
            }

            entries.Add(entry);
            entry = null;
            field = null;
            hasId = false;
            hasTranslation = false;
        }

        PoEntry Current(int line)
        {
            if (hasTranslation)
            {
                Finish(line);
            }

            return entry ??= new PoEntry();
        }

        for (int i = 0; i < lines.Length; i++)
        {
            int number = i + 1;
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("#~", StringComparison.Ordinal) ||
                line.StartsWith("#|", StringComparison.Ordinal))
            {
                continue;
            }

            if (line[0] == '#')
            {
                PoEntry target = Current(number);
                string body = line.Length > 2 ? line[2..].Trim() : "";
                switch (line.Length > 1 ? line[1] : ' ')
                {
                    case '.':
                        target.ExtractedComments.Add(body);
                        break;
                    case ':':
                        target.References.AddRange(body.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                        break;
                    case ',':
                        target.Flags.AddRange(
                            body.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                        break;
                    default:
                        target.TranslatorComments.Add(line.Length > 1 ? line[1..].TrimStart() : "");
                        break;
                }

                continue;
            }

            if (line[0] == '"')
            {
                if (entry is null || field is null)
                {
                    throw new InvalidDataException($"{source}:{number}: a string without a keyword before it.");
                }

                string more = ParseString(line, source, number);
                switch (field)
                {
                    case "msgctxt":
                        entry.Context += more;
                        break;
                    case "msgid":
                        entry.Id += more;
                        break;
                    default:
                        entry.Translation += more;
                        break;
                }

                continue;
            }

            int space = line.IndexOf(' ', StringComparison.Ordinal);
            string keyword = space < 0 ? line : line[..space];
            string value = space < 0 ? "" : ParseString(line[(space + 1)..].Trim(), source, number);
            switch (keyword)
            {
                case "msgctxt":
                    Current(number).Context = value;
                    if (hasId)
                    {
                        throw new InvalidDataException($"{source}:{number}: msgctxt after msgid.");
                    }

                    break;
                case "msgid":
                    Current(number).Id = value;
                    if (hasId)
                    {
                        throw new InvalidDataException($"{source}:{number}: msgid without msgstr before it.");
                    }

                    hasId = true;
                    break;
                case "msgstr":
                    if (entry is null || !hasId || hasTranslation)
                    {
                        throw new InvalidDataException($"{source}:{number}: msgstr without msgid before it.");
                    }

                    entry.Translation = value;
                    hasTranslation = true;
                    break;
                default:
                    throw new InvalidDataException(keyword.StartsWith("msgid_plural", StringComparison.Ordinal) ||
                        keyword.StartsWith("msgstr[", StringComparison.Ordinal)
                        ? $"{source}:{number}: plural forms are not supported."
                        : $"{source}:{number}: unknown keyword '{keyword}'.");
            }

            field = keyword;
        }

        Finish(lines.Length);
        foreach (PoEntry e in entries)
        {
            if (e.Context is null && e.Id.Length == 0 && catalog.Header.Count == 0 && catalog.Entries.Count == 0)
            {
                ReadHeader(catalog, e.Translation);
            }
            else
            {
                catalog.Entries.Add(e);
            }
        }

        return catalog;
    }

    private static void ReadHeader(PoCatalog catalog, string text)
    {
        foreach (string line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                catalog.Header.Add(new(line[..colon].Trim(), line[(colon + 1)..].Trim()));
            }
        }
    }

    private static void WriteEntry(StringBuilder text, PoEntry entry)
    {
        foreach (string comment in entry.TranslatorComments)
        {
            text.Append(comment.Length == 0 ? "#\n" : $"# {OneLine(comment)}\n");
        }

        foreach (string comment in entry.ExtractedComments)
        {
            text.Append(CultureInfo.InvariantCulture, $"#. {OneLine(comment)}\n");
        }

        if (entry.References.Count > 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"#: {string.Join(' ', entry.References)}\n");
        }

        if (entry.Flags.Count > 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"#, {string.Join(", ", entry.Flags)}\n");
        }

        if (entry.Context is not null)
        {
            WriteString(text, "msgctxt", entry.Context);
        }

        WriteString(text, "msgid", entry.Id);
        WriteString(text, "msgstr", entry.Translation);
    }

    /// <summary>
    /// Keeps a comment on one line: line ends become the escape <c>\n</c>, as in a string.
    /// </summary>
    private static string OneLine(string comment) =>
        comment.Replace("\r", @"\r", StringComparison.Ordinal).Replace("\n", @"\n", StringComparison.Ordinal);

    private static void WriteString(StringBuilder text, string keyword, string value)
    {
        var parts = new List<string>();
        int start = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] == '\n' && i + 1 < value.Length)
            {
                parts.Add(value[start..(i + 1)]);
                start = i + 1;
            }
        }

        parts.Add(value[start..]);
        if (parts.Count == 1)
        {
            text.Append(CultureInfo.InvariantCulture, $"{keyword} \"{Escape(parts[0])}\"\n");
            return;
        }

        text.Append(CultureInfo.InvariantCulture, $"{keyword} \"\"\n");
        foreach (string part in parts)
        {
            text.Append(CultureInfo.InvariantCulture, $"\"{Escape(part)}\"\n");
        }
    }

    private static string Escape(string value)
    {
        var text = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            switch (c)
            {
                case '\\':
                    text.Append(@"\\");
                    break;
                case '"':
                    text.Append("\\\"");
                    break;
                case '\n':
                    text.Append(@"\n");
                    break;
                case '\t':
                    text.Append(@"\t");
                    break;
                case '\r':
                    text.Append(@"\r");
                    break;
                case < ' ' or '\u007F':
                    text.Append('\\').Append(Convert.ToString(c, 8).PadLeft(3, '0'));
                    break;
                default:
                    text.Append(c);
                    break;
            }
        }

        return text.ToString();
    }

    private static string ParseString(string token, string source, int line)
    {
        if (token.Length < 2 || token[0] != '"' || token[^1] != '"')
        {
            throw new InvalidDataException($"{source}:{line}: expected a string in double quotes.");
        }

        var text = new StringBuilder(token.Length);
        int end = token.Length - 1;
        for (int i = 1; i < end; i++)
        {
            char c = token[i];
            if (c == '"')
            {
                throw new InvalidDataException($"{source}:{line}: unescaped double quote inside a string.");
            }

            if (c != '\\')
            {
                text.Append(c);
                continue;
            }

            if (++i >= end)
            {
                throw new InvalidDataException($"{source}:{line}: string ends with a backslash.");
            }

            c = token[i];
            switch (c)
            {
                case 'n':
                    text.Append('\n');
                    break;
                case 't':
                    text.Append('\t');
                    break;
                case 'r':
                    text.Append('\r');
                    break;
                case 'a':
                    text.Append('\a');
                    break;
                case 'b':
                    text.Append('\b');
                    break;
                case 'f':
                    text.Append('\f');
                    break;
                case 'v':
                    text.Append('\v');
                    break;
                case '\\' or '"' or '\'' or '?':
                    text.Append(c);
                    break;
                case >= '0' and <= '7':
                    int digits = 0;
                    while (digits < 3 && i + digits < end && token[i + digits] is >= '0' and <= '7')
                    {
                        digits++;
                    }

                    text.Append((char)Convert.ToInt32(token.Substring(i, digits), 8));
                    i += digits - 1;
                    break;
                case 'x':
                    int hex = 0;
                    while (hex < 2 && i + 1 + hex < end && char.IsAsciiHexDigit(token[i + 1 + hex]))
                    {
                        hex++;
                    }

                    if (hex == 0)
                    {
                        throw new InvalidDataException($"{source}:{line}: \\x without hex digits.");
                    }

                    text.Append((char)int.Parse(
                        token.AsSpan(i + 1, hex), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += hex;
                    break;
                default:
                    throw new InvalidDataException($"{source}:{line}: unknown escape '\\{c}'.");
            }
        }

        return text.ToString();
    }
}
