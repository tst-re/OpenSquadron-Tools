using System.Text;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Tab;

/// <summary>
/// A TAB file: <c>KEY&lt;TAB&gt;value</c> lines, plain or encrypted (<c>lngm.dat</c>, <c>language.tab</c>).
/// </summary>
/// <remarks>
/// The model keeps the stored lines with their line ends and the bytes after the last line end, so
/// <see cref="Write"/> gives the bytes that <see cref="Read"/> was given. <see cref="SetValue"/> rewrites only the
/// lines of the key it changes. Keys and values are bytes in the game's code page; the readers of the engine are
/// <c>config.c</c> (<see cref="TabDialect.Config"/>) and <c>polyglot.c</c> (<see cref="TabDialect.Polyglot"/>).
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/tab.md"/>
public sealed class TabFile
{
    /// <summary>
    /// The signature of an encrypted file, as stored: <c>RCNE</c>.
    /// </summary>
    public static readonly byte[] Signature = "RCNE"u8.ToArray();

    private static readonly byte[] CrLf = [(byte)'\r', (byte)'\n'];

    /// <summary>
    /// Creates an empty, plain file.
    /// </summary>
    /// <param name="dialect">The reader the file is for.</param>
    public TabFile(TabDialect dialect)
    {
        Dialect = dialect;
    }

    /// <summary>
    /// Gets the reader the file is for.
    /// </summary>
    public TabDialect Dialect { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the file is stored encrypted, with <see cref="Signature"/>.
    /// </summary>
    public bool Encrypted { get; set; }

    /// <summary>
    /// Gets the lines, decrypted, in stored order.
    /// </summary>
    public List<TabLine> Lines { get; } = [];

    /// <summary>
    /// Gets or sets the decrypted bytes after the last line end that the readers do not take as a line: at most
    /// one byte, for example a DOS end-of-file mark 0x1A.
    /// </summary>
    public byte[] Tail { get; set; } = [];

    /// <summary>
    /// Reads a TAB file.
    /// </summary>
    /// <param name="data">The file.</param>
    /// <param name="dialect">The reader the file is for.</param>
    /// <param name="source">The file's name, for error messages.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidDataException">The text has a NUL byte.</exception>
    public static TabFile Read(ReadOnlySpan<byte> data, TabDialect dialect, string source)
    {
        var file = new TabFile(dialect) { Encrypted = data.StartsWith(Signature) };
        byte[] text = file.Encrypted ? data[Signature.Length..].ToArray() : data.ToArray();
        if (file.Encrypted)
        {
            TextCipher.ApplyTabKey(text);
        }

        int nul = Array.IndexOf(text, (byte)0);
        if (nul >= 0)
        {
            throw new InvalidDataException($"{source}: NUL byte at text offset {nul}.");
        }

        int at = 0;
        while (at < text.Length)
        {
            int end = at;
            while (end < text.Length && !IsLineEnd(text[end]))
            {
                end++;
            }

            int next = end;
            while (next < text.Length && IsLineEnd(text[next]))
            {
                next++;
            }

            if (next == end && end - at <= 1)
            {
                file.Tail = text[at..end];
                break;
            }

            file.Lines.Add(new TabLine { Content = text[at..end], End = text[end..next] });
            at = next;
        }

        return file;
    }

    /// <summary>
    /// Writes the file.
    /// </summary>
    /// <returns>The file's bytes.</returns>
    public byte[] Write()
    {
        using var stream = new MemoryStream();
        foreach (TabLine line in Lines)
        {
            stream.Write(line.Content);
            stream.Write(line.End);
        }

        stream.Write(Tail);
        byte[] text = stream.ToArray();
        if (!Encrypted)
        {
            return text;
        }

        TextCipher.ApplyTabKey(text);
        return [.. Signature, .. text];
    }

    /// <summary>
    /// Gets the entries as the game's reader sees them, in stored order; a key that occurs twice is listed twice.
    /// </summary>
    /// <returns>The upper-cased key and the decoded value of every line.</returns>
    public IEnumerable<(string Key, byte[] Value)> Entries() =>
        Lines.Select(line =>
        {
            (byte[] key, byte[] value) = Split(line.Content);
            return (KeyOf(key), value);
        });

    /// <summary>
    /// Finds the value of a key, as the game's reader decodes it: the first line with the key.
    /// </summary>
    /// <param name="key">The key, case ignored.</param>
    /// <returns>The value, or null when no line has the key.</returns>
    public byte[]? Find(string key)
    {
        string wanted = UpperAscii(key);
        foreach ((string k, byte[] value) in Entries())
        {
            if (k == wanted)
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>
    /// Sets the value of a key. Lines of the key whose value is already <paramref name="value"/> are kept as they
    /// are; the other lines of the key are rewritten with the stored key and the encoded value; a missing key is
    /// added as a new line at the end, with the line end of the file's other lines.
    /// </summary>
    /// <param name="key">The key, as written to a new line.</param>
    /// <param name="value">The value, as the game's reader is to see it.</param>
    /// <returns>True when a line changed or was added.</returns>
    /// <exception cref="ArgumentException">The key or value cannot be stored in this dialect.</exception>
    public bool SetValue(string key, byte[] value)
    {
        if (!CanStoreKey(key))
        {
            throw new ArgumentException($"Key '{key}' cannot be stored in a TAB file.", nameof(key));
        }

        byte[] keyBytes = Encoding.ASCII.GetBytes(key);
        byte[] encoded = EncodeValue(value);
        string wanted = UpperAscii(key);
        bool found = false;
        bool changed = false;
        foreach (TabLine line in Lines)
        {
            (byte[] lineKey, byte[] lineValue) = Split(line.Content);
            if (KeyOf(lineKey) != wanted)
            {
                continue;
            }

            found = true;
            if (!lineValue.AsSpan().SequenceEqual(value))
            {
                int tab = Array.IndexOf(line.Content, (byte)'\t');
                byte[] storedKey = tab >= 0 ? line.Content[..tab] : line.Content;
                line.Content = [.. storedKey, (byte)'\t', .. encoded];
                changed = true;
            }
        }

        if (found)
        {
            return changed;
        }

        byte[] end = Lines.LastOrDefault(l => l.End.Length > 0)?.End ?? CrLf;
        if (Lines.Count > 0 && Lines[^1].End.Length == 0)
        {
            Lines[^1].End = end;
        }

        Lines.Add(new TabLine { Content = [.. keyBytes, (byte)'\t', .. encoded], End = end });
        return true;
    }

    /// <summary>
    /// Tells whether <see cref="SetValue"/> can write a key: printable ASCII without spaces and backslashes.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>True when the key can be written.</returns>
    public static bool CanStoreKey(string key) => key.Length > 0 && !key.Any(c => c is < '!' or > '~' or '\\');

    /// <summary>
    /// Encodes a value so that the reader of <see cref="Dialect"/> decodes it back.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The bytes to store after the TAB.</returns>
    /// <exception cref="ArgumentException">The value has a byte the dialect cannot store (NUL; CR in
    /// <see cref="TabDialect.Polyglot"/>).</exception>
    public byte[] EncodeValue(ReadOnlySpan<byte> value)
    {
        var bytes = new List<byte>(value.Length);
        foreach (byte b in value)
        {
            if (b == 0 || (Dialect == TabDialect.Polyglot && b == (byte)'\r'))
            {
                throw new ArgumentException($"A {Dialect} value cannot hold byte 0x{b:X2}.", nameof(value));
            }

            if (Dialect == TabDialect.Polyglot)
            {
                bytes.Add(b == (byte)'\n' ? (byte)0x0B : b);
                continue;
            }

            switch (b)
            {
                case (byte)'\\':
                    bytes.AddRange("\\\\"u8);
                    break;
                case (byte)'\n':
                    bytes.AddRange("\\n"u8);
                    break;
                case (byte)'\r':
                    bytes.AddRange("\\r"u8);
                    break;
                case (byte)'\t':
                    bytes.AddRange("\\t"u8);
                    break;
                case < 0x20 or 0x7F:
                    bytes.AddRange(Encoding.ASCII.GetBytes($"\\x{b:x2}"));
                    break;
                default:
                    bytes.Add(b);
                    break;
            }
        }

        return [.. bytes];
    }

    /// <summary>
    /// Decodes the C escapes of a <c>lngm.dat</c> line as <c>config_UnescapeCString_4C863D</c> does, quirks
    /// included: an octal escape takes the three characters after the backslash, digits or not.
    /// </summary>
    /// <param name="line">The stored line.</param>
    /// <returns>The decoded line.</returns>
    public static byte[] Unescape(ReadOnlySpan<byte> line)
    {
        var result = new List<byte>(line.Length);
        int i = 0;
        while (i < line.Length)
        {
            if (line[i] != (byte)'\\')
            {
                result.Add(line[i++]);
                continue;
            }

            byte next = i + 1 < line.Length ? line[i + 1] : (byte)0;
            if (next is >= (byte)'0' and <= (byte)'9')
            {
                int digit = 1;
                byte value = 0;
                while (digit < 4 && i + digit < line.Length)
                {
                    value = (byte)((line[i + digit] - '0') | (8 * value));
                    digit++;
                }

                result.Add(value);
                i += digit;
                continue;
            }

            switch (next)
            {
                case (byte)'x' or (byte)'X':
                    if (i + 3 < line.Length && IsHex(line[i + 2]) && IsHex(line[i + 3]))
                    {
                        result.Add((byte)((HexValue(line[i + 2]) << 4) | HexValue(line[i + 3])));
                        i += 4;
                    }
                    else if (i + 2 < line.Length && line[i + 2] is >= (byte)'0' and <= (byte)'9')
                    {
                        result.Add((byte)(line[i + 2] - '0'));
                        i += 3;
                    }
                    else
                    {
                        i++;
                    }

                    break;
                case (byte)'"' or (byte)'\'' or (byte)'?' or (byte)'\\':
                    result.Add(next);
                    i += 2;
                    break;
                case (byte)'a':
                    result.Add(7);
                    i += 2;
                    break;
                case (byte)'b':
                    result.Add(8);
                    i += 2;
                    break;
                case (byte)'f':
                    result.Add(12);
                    i += 2;
                    break;
                case (byte)'n':
                    result.Add(10);
                    i += 2;
                    break;
                case (byte)'r':
                    result.Add(13);
                    i += 2;
                    break;
                case (byte)'t':
                    result.Add(9);
                    i += 2;
                    break;
                case (byte)'v':
                    result.Add(11);
                    i += 2;
                    break;
                default:
                    i++;
                    break;
            }
        }

        return [.. result];
    }

    private (byte[] Key, byte[] Value) Split(byte[] content)
    {
        byte[] line = Dialect == TabDialect.Config ? Unescape(content) : content;
        int tab = Array.IndexOf(line, (byte)'\t');
        if (tab < 0)
        {
            return (line, []);
        }

        byte[] value = line[(tab + 1)..];
        if (Dialect == TabDialect.Polyglot)
        {
            value = [.. value.Select(b => b == 0x0B ? (byte)'\n' : b)];
        }

        return (line[..tab], value);
    }

    private static string KeyOf(byte[] key) => UpperAscii(Windows1252.Decode(key));

    /// <summary>
    /// Upper-cases <c>a</c>-<c>z</c> only, as <c>_strupr</c> does in the C locale.
    /// </summary>
    private static string UpperAscii(string key) =>
        string.Create(key.Length, key, static (chars, source) =>
        {
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                chars[i] = c is >= 'a' and <= 'z' ? (char)(c - 32) : c;
            }
        });

    private static bool IsLineEnd(byte b) => b is (byte)'\r' or (byte)'\n';

    private static bool IsHex(byte b) => b is >= (byte)'0' and <= (byte)'9' or >= (byte)'a' and <= (byte)'f'
        or >= (byte)'A' and <= (byte)'F';

    private static int HexValue(byte b) => b <= (byte)'9' ? b - '0' : (b | 0x20) - 'a' + 10;
}
