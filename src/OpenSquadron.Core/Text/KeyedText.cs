namespace OpenSquadron.Core.Text;

/// <summary>
/// A string of the form <c>\KEY\default</c>, as the strings of the first TXT language are stored.
/// </summary>
/// <param name="Prefix">The stored <c>\KEY\</c> part, both backslashes included; empty when the string has no
/// key.</param>
/// <param name="Key">The key, upper-cased as the game looks it up; null when the string has no key.</param>
/// <param name="Default">The text after the key: what the game shows without an override.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md#strings"/>
internal sealed record KeyedText(byte[] Prefix, string? Key, byte[] Default)
{
    /// <summary>
    /// Splits a stored string. A string that does not start with a backslash, or has no second one, has no key.
    /// </summary>
    public static KeyedText Parse(byte[] text)
    {
        int second = text.Length > 0 && text[0] == (byte)'\\' ? Array.IndexOf(text, (byte)'\\', 1) : -1;
        if (second < 0)
        {
            return new KeyedText([], null, text);
        }

        string key = Windows1252.Decode(text.AsSpan(1, second - 1));
        string upper = string.Concat(key.Select(c => c is >= 'a' and <= 'z' ? (char)(c - 32) : c));
        return new KeyedText(text[..(second + 1)], upper, text[(second + 1)..]);
    }
}
