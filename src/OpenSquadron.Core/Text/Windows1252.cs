using System.Text;

namespace OpenSquadron.Core.Text;

/// <summary>
/// The Windows-1252 code page of the game's texts, converted without loss in both directions.
/// </summary>
/// <remarks>
/// Uses the code page of .NET (<see cref="CodePagesEncodingProvider"/>) with exception fallbacks. Every byte
/// decodes and encodes back to itself; the five bytes Windows-1252 leaves undefined (0x81, 0x8D, 0x8F, 0x90, 0x9D)
/// map to the C1 control characters of the same value. Encoding never substitutes a similar character (the
/// default "best fit" of .NET would turn <c>ą</c> into <c>a</c>): a character outside the code page is an error.
/// </remarks>
public static class Windows1252
{
    private static readonly Encoding CodePage = CreateEncoding();

    /// <summary>
    /// Decodes bytes to text.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>One character per byte.</returns>
    public static string Decode(ReadOnlySpan<byte> bytes) => CodePage.GetString(bytes);

    /// <summary>
    /// Encodes text to bytes.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="bytes">The bytes, one per character; null when the text has a character outside the code
    /// page.</param>
    /// <param name="unsupported">The first character outside the code page; <c>'\0'</c> when there is none.</param>
    /// <returns>True when every character is in the code page.</returns>
    public static bool TryEncode(string text, out byte[]? bytes, out char unsupported)
    {
        try
        {
            bytes = CodePage.GetBytes(text);
            unsupported = '\0';
            return true;
        }
        catch (EncoderFallbackException e)
        {
            bytes = null;
            unsupported = e.CharUnknown != '\0' ? e.CharUnknown : e.CharUnknownHigh;
            return false;
        }
    }

    private static Encoding CreateEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    }
}
