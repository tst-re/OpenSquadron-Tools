using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Tests.Text;

public class TextCipherTests
{
    [Fact]
    public void Chain_matches_a_vector_worked_out_by_hand()
    {
        // 'A' ^ 0xF5 = 0xB4, 'B' ^ 0xB4 = 0xF6, 0x00 ^ 0xF6 = 0xF6.
        byte[] encrypted = [0xB4, 0xF6, 0xF6];

        Assert.Equal(encrypted, TextCipher.EncryptChain("AB\0"u8));
        Assert.Equal("AB\0"u8.ToArray(), TextCipher.DecryptChain(encrypted));
    }

    [Fact]
    public void Chain_decrypts_what_it_encrypts_for_every_byte_value()
    {
        byte[] plain =
        [
            .. Enumerable.Range(0, 256).Select(i => (byte)i),
            .. Enumerable.Range(0, 256).Select(i => (byte)(255 - i)),
        ];

        Assert.Equal(plain, TextCipher.DecryptChain(TextCipher.EncryptChain(plain)));
    }

    [Fact]
    public void Empty_run_stays_empty()
    {
        Assert.Empty(TextCipher.EncryptChain([]));
        Assert.Empty(TextCipher.DecryptChain([]));
    }

    [Fact]
    public void Tab_key_is_its_own_inverse()
    {
        byte[] bytes = "KEY\tvalue\r\n"u8.ToArray();
        byte[] copy = [.. bytes];

        TextCipher.ApplyTabKey(bytes);
        Assert.Equal((byte)('K' ^ 0xDD), bytes[0]);
        TextCipher.ApplyTabKey(bytes);

        Assert.Equal(copy, bytes);
    }
}
