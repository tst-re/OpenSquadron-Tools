using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// One line of an SLB file, line end included, with the scans the engine's readers apply to it.
/// </summary>
/// <param name="Bytes">The bytes of the line up to and including its LF (none on the last line).</param>
/// <param name="Number">The line number, from 1.</param>
internal sealed record SlbLine(byte[] Bytes, int Number)
{
    /// <summary>
    /// Gets the first token as <c>sscanf("%s")</c> reads it: the first run of bytes that are not white space; empty
    /// for a blank line.
    /// </summary>
    public string FirstToken
    {
        get
        {
            int start = SkipSpace(0);
            int end = start;
            while (end < Bytes.Length && !IsSpace(Bytes[end]))
            {
                ++end;
            }

            return Windows1252.Decode(Bytes.AsSpan(start, end - start));
        }
    }

    /// <summary>
    /// Gets the offset after <see cref="FirstToken"/>.
    /// </summary>
    public int FirstTokenEnd
    {
        get
        {
            int end = SkipSpace(0);
            while (end < Bytes.Length && !IsSpace(Bytes[end]))
            {
                ++end;
            }

            return end;
        }
    }

    /// <summary>
    /// Gets the second token as <c>sscanf("%s %s")</c> reads it; empty when there is none.
    /// </summary>
    public string SecondToken
    {
        get
        {
            int start = SkipSpace(FirstTokenEnd);
            int end = start;
            while (end < Bytes.Length && !IsSpace(Bytes[end]))
            {
                ++end;
            }

            return Windows1252.Decode(Bytes.AsSpan(start, end - start));
        }
    }

    /// <summary>
    /// Gets the column of the first non-blank byte, or 1 for a blank line.
    /// </summary>
    public int FirstColumn
    {
        get
        {
            int start = SkipSpace(0);
            return start < Bytes.Length ? start + 1 : 1;
        }
    }

    /// <summary>
    /// Returns whether a byte is white space for <c>sscanf</c> (<c>isspace</c> in the C locale).
    /// </summary>
    public static bool IsSpace(byte b) => b is (byte)' ' or (byte)'\t' or (byte)'\n' or (byte)'\v' or (byte)'\f'
        or (byte)'\r';

    /// <summary>
    /// Returns the offset after <paramref name="count"/> tokens separated by spaces and TABs, as
    /// <c>str_SkipTokens_505307</c> (and <c>script_GetToken_511798</c>) skip them.
    /// </summary>
    public int SkipTokens(int count)
    {
        int i = 0;
        while (i < Bytes.Length && Bytes[i] is (byte)' ' or (byte)'\t')
        {
            ++i;
        }

        while (count-- > 0)
        {
            while (i < Bytes.Length && Bytes[i] is (byte)' ' or (byte)'\t')
            {
                ++i;
            }

            while (i < Bytes.Length && Bytes[i] is not ((byte)' ' or (byte)'\t' or 0))
            {
                ++i;
            }
        }

        return i;
    }

    /// <summary>
    /// Returns the rest of the line from an offset as <c>str_TrimString_505220</c> trims it: without leading spaces
    /// and TABs and without at most two final CR or LF bytes.
    /// </summary>
    /// <param name="offset">Where the value starts.</param>
    /// <returns>The value and its column.</returns>
    public (string Value, int Column) Trimmed(int offset)
    {
        int start = offset;
        while (start < Bytes.Length && Bytes[start] is (byte)' ' or (byte)'\t')
        {
            ++start;
        }

        int end = Bytes.Length;
        for (int i = 0; i < 2 && end > start && Bytes[end - 1] is (byte)'\n' or (byte)'\r'; i++)
        {
            --end;
        }

        return (Windows1252.Decode(Bytes.AsSpan(start, end - start)), start + 1);
    }

    /// <summary>
    /// Reads numbers as <c>sscanf</c> does with a format of <c>%d</c>, <c>%ld</c> and <c>%lx</c> conversions
    /// separated by blanks: each conversion skips white space and reads as many characters as fit; the first one that
    /// does not match ends the scan.
    /// </summary>
    /// <param name="offset">Where the scan starts.</param>
    /// <param name="hex">For each conversion: true for <c>%lx</c>, false for <c>%d</c> or <c>%ld</c>.</param>
    /// <returns>The values read, fewer than <paramref name="hex"/> when the scan ends early, and the column where it
    /// ended.</returns>
    public (List<long> Values, int Column) ScanNumbers(int offset, params bool[] hex)
    {
        var values = new List<long>();
        int i = offset;
        foreach (bool isHex in hex)
        {
            i = SkipSpace(i);
            int start = i;
            bool negative = false;
            if (i < Bytes.Length && Bytes[i] is (byte)'+' or (byte)'-')
            {
                negative = Bytes[i] == (byte)'-';
                ++i;
            }

            if (isHex && i + 1 < Bytes.Length && Bytes[i] == (byte)'0' && Bytes[i + 1] is (byte)'x' or (byte)'X'
                && i + 2 < Bytes.Length && HexDigit(Bytes[i + 2]) >= 0)
            {
                i += 2;
            }

            ulong value = 0;
            int digits = 0;
            while (i < Bytes.Length && (isHex ? HexDigit(Bytes[i]) : DecimalDigit(Bytes[i])) is int digit and >= 0)
            {
                value = unchecked((value * (isHex ? 16UL : 10UL)) + (ulong)digit);
                ++digits;
                ++i;
            }

            if (digits == 0)
            {
                return (values, start + 1);
            }

            uint bits = unchecked((uint)(negative ? 0UL - value : value));
            values.Add(isHex ? bits : unchecked((int)bits));
        }

        return (values, i + 1);
    }

    private static int DecimalDigit(byte b) => b is >= (byte)'0' and <= (byte)'9' ? b - '0' : -1;

    private static int HexDigit(byte b) => b switch
    {
        >= (byte)'0' and <= (byte)'9' => b - '0',
        >= (byte)'a' and <= (byte)'f' => b - 'a' + 10,
        >= (byte)'A' and <= (byte)'F' => b - 'A' + 10,
        _ => -1,
    };

    private int SkipSpace(int i)
    {
        while (i < Bytes.Length && IsSpace(Bytes[i]))
        {
            ++i;
        }

        return i;
    }
}
