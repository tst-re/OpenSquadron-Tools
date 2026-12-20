using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Tests.Text;

public class Windows1252Tests
{
    [Fact]
    public void Every_byte_decodes_and_encodes_back_to_itself()
    {
        byte[] all = [.. Enumerable.Range(0, 256).Select(i => (byte)i)];

        string text = Windows1252.Decode(all);

        Assert.True(Windows1252.TryEncode(text, out byte[]? bytes, out _));
        Assert.Equal(all, bytes);
    }

    [Theory]
    [InlineData(0x80, '€')]
    [InlineData(0x9F, 'Ÿ')]
    [InlineData(0x81, '\u0081')]
    [InlineData(0xE9, 'é')]
    [InlineData(0x41, 'A')]
    public void Bytes_map_to_the_code_page_characters(int b, char c) =>
        Assert.Equal(c.ToString(), Windows1252.Decode([(byte)b]));

    [Theory]
    [InlineData("zaąż", 'ą')]
    [InlineData("→", '→')]
    [InlineData("ok \U0001F600", '\uD83D')]
    public void Character_outside_the_code_page_is_reported(string text, char expected)
    {
        Assert.False(Windows1252.TryEncode(text, out byte[]? bytes, out char unsupported));
        Assert.Null(bytes);
        Assert.Equal(expected, unsupported);
    }
}
