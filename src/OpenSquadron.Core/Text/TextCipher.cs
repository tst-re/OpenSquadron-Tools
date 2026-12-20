namespace OpenSquadron.Core.Text;

/// <summary>
/// The two ciphers of the game's text files: the chained XOR of the TXT tables and the fixed XOR of the TAB files.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md#encryption"/>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/tab.md#encryption"/>
public static class TextCipher
{
    /// <summary>
    /// The "previous encrypted byte" before the first byte of a chained run (TXT tables).
    /// </summary>
    public const byte ChainSeed = 0xF5;

    /// <summary>
    /// The key every byte after the signature of an encrypted TAB file is XORed with.
    /// </summary>
    public const byte TabKey = 0xDD;

    /// <summary>
    /// Decrypts one chained run: each plain byte is the encrypted byte XOR the encrypted byte before it, and
    /// <see cref="ChainSeed"/> before the first.
    /// </summary>
    /// <param name="encrypted">The encrypted run.</param>
    /// <returns>The plain bytes, as many as <paramref name="encrypted"/> has.</returns>
    public static byte[] DecryptChain(ReadOnlySpan<byte> encrypted)
    {
        var plain = new byte[encrypted.Length];
        byte previous = ChainSeed;
        for (int i = 0; i < encrypted.Length; i++)
        {
            plain[i] = (byte)(encrypted[i] ^ previous);
            previous = encrypted[i];
        }

        return plain;
    }

    /// <summary>
    /// Encrypts one chained run, the reverse of <see cref="DecryptChain"/>.
    /// </summary>
    /// <param name="plain">The plain run.</param>
    /// <returns>The encrypted bytes, as many as <paramref name="plain"/> has.</returns>
    public static byte[] EncryptChain(ReadOnlySpan<byte> plain)
    {
        var encrypted = new byte[plain.Length];
        byte previous = ChainSeed;
        for (int i = 0; i < plain.Length; i++)
        {
            previous = (byte)(plain[i] ^ previous);
            encrypted[i] = previous;
        }

        return encrypted;
    }

    /// <summary>
    /// XORs every byte with <see cref="TabKey"/>. The cipher is its own inverse: the same call encrypts and
    /// decrypts.
    /// </summary>
    /// <param name="bytes">The bytes, changed in place.</param>
    public static void ApplyTabKey(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] ^= TabKey;
        }
    }
}
