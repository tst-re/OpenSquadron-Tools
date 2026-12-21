using OpenSquadron.Core.Formats.Clami;

namespace OpenSquadron.Core.Tests.Formats.Clami;

/// <summary>
/// <see cref="ClamiString.Decode"/>: the escapes the compiler decodes and the backslashes it keeps.
/// </summary>
public class ClamiStringTests
{
    [Theory]
    [InlineData("a\\\\b", new byte[] { (byte)'a', (byte)'\\', (byte)'b' })]
    [InlineData("\\n\\r\\t", new byte[] { 10, 13, 9 })]
    [InlineData("\\101\\0000", new byte[] { (byte)'A', 0, (byte)'0' })]
    [InlineData("\\277", new byte[] { 0xBF })]
    [InlineData("\\18x", new byte[] { 0x48 })]
    public void Escapes_are_decoded(string raw, byte[] expected)
    {
        var kept = new List<int>();

        Assert.Equal(expected, ClamiString.Decode(System.Text.Encoding.Latin1.GetBytes(raw), kept));
        Assert.Empty(kept);
    }

    [Theory]
    [InlineData("\\q", new[] { 0 })]
    [InlineData("a\\", new[] { 1 })]
    [InlineData("\\1x", new[] { 0 })]
    [InlineData("\\3ab", new[] { 0 })]
    public void Other_backslashes_are_kept(string raw, int[] offsets)
    {
        var kept = new List<int>();

        byte[] bytes = System.Text.Encoding.Latin1.GetBytes(raw);

        Assert.Equal(bytes, ClamiString.Decode(bytes, kept));
        Assert.Equal(offsets, kept);
    }
}
