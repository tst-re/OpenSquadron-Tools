using OpenSquadron.Core.Formats.Hmt;

namespace OpenSquadron.Core.Tests.Formats.Hmt;

/// <summary>
/// Decoding of every pixel class to R, G, B, A, as the renderer converts them.
/// </summary>
public class HmtTextureDecodeTests
{
    private static HmtTexture Texture(
        HmtPixelClass pixelClass, HmtTextureAttributes flags, int width, int height, byte[] pixels,
        byte[]? palette = null, byte[]? alphaMap = null, HmtColor key = default, byte alphaMapScaleExp = 0) =>
        new()
        {
            Name = "test",
            Width = width,
            Height = height,
            LevelCount = 1,
            AlphaMapScaleExp = alphaMapScaleExp,
            PixelClass = pixelClass,
            Flags = flags,
            ColorKey = key,
            Pixels = pixels,
            Palette = palette ?? [],
            AlphaMap = alphaMap ?? [],
        };

    [Fact]
    public void Pal16_reads_the_high_nibble_first()
    {
        byte[] palette = new byte[48];
        palette[3] = 10;
        palette[6] = 20;
        palette[45] = 150;

        // Width 3: two bytes per row, the low nibble of the second byte is not a pixel.
        byte[] rgba = Texture(HmtPixelClass.Pal16, 0, 3, 1, [0x12, 0xF0], palette).DecodeRgba();

        Assert.Equal(new byte[] { 10, 0, 0, 255, 20, 0, 0, 255, 150, 0, 0, 255 }, rgba);
    }

    [Fact]
    public void Pal256_with_alpha_takes_the_alpha_of_the_entry()
    {
        byte[] palette = new byte[1024];
        palette[4 * 200] = 1;
        palette[(4 * 200) + 1] = 2;
        palette[(4 * 200) + 2] = 3;
        palette[(4 * 200) + 3] = 77;

        byte[] rgba = Texture(HmtPixelClass.Pal256, HmtTextureAttributes.Alpha, 1, 1, [200], palette).DecodeRgba();

        Assert.Equal(new byte[] { 1, 2, 3, 77 }, rgba);
    }

    [Fact]
    public void Color_key_makes_matching_pixels_transparent()
    {
        byte[] palette = new byte[48];
        palette[3] = 255;
        palette[5] = 255;

        byte[] rgba = Texture(
            HmtPixelClass.Pal16, HmtTextureAttributes.ColorKey, 2, 1, [0x01], palette,
            key: new HmtColor(255, 0, 255, 99)).DecodeRgba();

        Assert.Equal(new byte[] { 0, 0, 0, 255, 255, 0, 255, 0 }, rgba);
    }

    [Fact]
    public void Color_key_without_its_flag_is_ignored()
    {
        byte[] rgba = Texture(HmtPixelClass.Rgb, 0, 1, 1, [1, 2, 3], key: new HmtColor(1, 2, 3, 0)).DecodeRgba();

        Assert.Equal(new byte[] { 1, 2, 3, 255 }, rgba);
    }

    [Fact]
    public void Argb1555_expands_five_bits_and_takes_alpha_from_bit_15()
    {
        byte[] rgba = Texture(HmtPixelClass.Argb1555, 0, 2, 1, [0x00, 0xFC, 0x1F, 0x00]).DecodeRgba();

        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 0, 255, 0 }, rgba);
    }

    [Fact]
    public void Argb1555_with_a_packed_alpha_map_takes_alpha_from_the_map()
    {
        // 4 x 2 pixels at scale 2^1: two values per row, packed into one byte; one row of values.
        byte[] pixels = new byte[16];
        byte[] rgba = Texture(
            HmtPixelClass.Argb1555, HmtTextureAttributes.AlphaMap4, 4, 2, pixels, alphaMap: [0x3C],
            alphaMapScaleExp: 1).DecodeRgba();

        byte[] alpha = [.. Enumerable.Range(0, 8).Select(i => rgba[(4 * i) + 3])];
        Assert.Equal(new byte[] { 0x33, 0x33, 0xCC, 0xCC, 0x33, 0x33, 0xCC, 0xCC }, alpha);
    }

    [Fact]
    public void Rgb_with_alpha_reads_four_bytes()
    {
        byte[] rgba = Texture(HmtPixelClass.Rgb, HmtTextureAttributes.Alpha, 1, 1, [4, 5, 6, 7]).DecodeRgba();

        Assert.Equal(new byte[] { 4, 5, 6, 7 }, rgba);
    }

    [Theory]
    [InlineData(
        HmtTextureAttributes.None, new byte[] { 0xA5 }, new byte[] { 0xAA, 0xAA, 0xAA, 255, 0x55, 0x55, 0x55, 255 })]
    [InlineData(
        HmtTextureAttributes.IntensityAlpha, new byte[] { 0xA5 },
        new byte[] { 0xAA, 0xAA, 0xAA, 0xAA, 0x55, 0x55, 0x55, 0x55 })]
    [InlineData(
        HmtTextureAttributes.Alpha, new byte[] { 0xA5, 0x3C },
        new byte[] { 0xAA, 0xAA, 0xAA, 0x55, 0x33, 0x33, 0x33, 0xCC })]
    public void I4_pixels_decode_by_their_flags(HmtTextureAttributes flags, byte[] pixels, byte[] expected)
    {
        Assert.Equal(expected, Texture(HmtPixelClass.I4, flags, 2, 1, pixels).DecodeRgba());
    }

    [Theory]
    [InlineData(HmtTextureAttributes.None, new byte[] { 0x80 }, new byte[] { 0x80, 0x80, 0x80, 255 })]
    [InlineData(HmtTextureAttributes.IntensityAlpha, new byte[] { 0x80 }, new byte[] { 0x80, 0x80, 0x80, 0x80 })]
    [InlineData(HmtTextureAttributes.Alpha, new byte[] { 0x80, 0x11 }, new byte[] { 0x80, 0x80, 0x80, 0x11 })]
    [InlineData(HmtTextureAttributes.ColorKey, new byte[] { 0x80 }, new byte[] { 0x80, 0x80, 0x80, 0 })]
    public void I8_pixels_decode_by_their_flags(HmtTextureAttributes flags, byte[] pixels, byte[] expected)
    {
        HmtTexture texture = Texture(HmtPixelClass.I8, flags, 1, 1, pixels, key: new HmtColor(0x80, 0x80, 0x80, 0));

        Assert.Equal(expected, texture.DecodeRgba());
    }

    [Fact]
    public void Texture_too_large_for_one_array_is_refused()
    {
        HmtTexture texture = Texture(HmtPixelClass.Pal16, 0, 65535, 65535, [0]);

        Assert.Throws<InvalidOperationException>(texture.DecodeRgba);
    }
}
