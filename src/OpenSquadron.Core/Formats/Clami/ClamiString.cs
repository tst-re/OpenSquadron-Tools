using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Decodes the escapes of a CLAMI string literal as the compiler does (<c>script_EvalExpression_51ADF5</c>).
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#string-literals"/>
public static class ClamiString
{
    /// <summary>
    /// Gets the text of an expression that is one string literal.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>The text with its escapes decoded; null for any other expression.</returns>
    public static string? ValueOf(ClamiExpression? expression)
    {
        while (expression is ClamiParenthesized parenthesized)
        {
            expression = parenthesized.Inner;
        }

        return expression is ClamiLiteral { Kind: ClamiTokenKind.StringLiteral, Text.Length: >= 2 } literal &&
            Windows1252.TryEncode(literal.Text[1..^1], out byte[]? bytes, out _)
                ? Windows1252.Decode(Decode(bytes))
                : null;
    }

    /// <summary>
    /// Decodes the bytes between the quotes of a string literal.
    /// </summary>
    /// <param name="raw">The literal without its quotes.</param>
    /// <param name="kept">Receives the offset in <paramref name="raw"/> of each backslash the compiler keeps as
    /// written, because no escape follows it.</param>
    /// <returns>The bytes of the string.</returns>
    /// <remarks>
    /// <c>\\</c>, <c>\n</c>, <c>\r</c> and <c>\t</c> give one byte. A backslash followed by <c>0</c>, <c>1</c> or
    /// <c>2</c> and at least two more bytes gives the byte <c>(o1 &lt;&lt; 6) | ((o2 - '0') * 8 &amp; 0xFF) |
    /// (o3 - '0')</c>, low 8 bits; only the first digit is checked, so for octal digits this is the octal value.
    /// Any other backslash is kept and the next byte is read as usual.
    /// </remarks>
    public static byte[] Decode(ReadOnlySpan<byte> raw, List<int>? kept = null)
    {
        var bytes = new List<byte>(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            int value = raw[i];
            if (value == '\\' && i < raw.Length - 1)
            {
                switch (raw[i + 1])
                {
                    case (byte)'0' or (byte)'1' or (byte)'2' when i < raw.Length - 3:
                        value = ((raw[i + 3] - '0') | ((8 * raw[i + 2]) + 0x80) | ((raw[i + 1] - '0') << 6)) & 0xFF;
                        i += 3;
                        break;
                    case (byte)'\\':
                        ++i;
                        break;
                    case (byte)'n':
                        value = '\n';
                        ++i;
                        break;
                    case (byte)'r':
                        value = '\r';
                        ++i;
                        break;
                    case (byte)'t':
                        value = '\t';
                        ++i;
                        break;
                    default:
                        kept?.Add(i);
                        break;
                }
            }
            else if (value == '\\')
            {
                kept?.Add(i);
            }

            bytes.Add((byte)value);
        }

        return [.. bytes];
    }
}
