namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// Record sizes and field offsets of an HMT file, and the sizes of its pixel blocks.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md"/>
internal static class HmtLayout
{
    public const int HeaderSize = 8;
    public const int MaterialSize = 36;
    public const int MaterialTextureIndex = 0x02;
    public const int MaterialAmbient = 0x04;
    public const int MaterialDiffuse = 0x08;
    public const int MaterialSpecular = 0x0C;
    public const int MaterialShininess = 0x10;
    public const int MaterialName = 0x14;
    public const int MaterialNameSize = 16;
    public const int TextureSectionHeaderSize = 4;
    public const int TextureSize = 52;
    public const int TextureData = 0x00;
    public const int TexturePalette = 0x20;
    public const int TextureName = 0x24;
    public const int TextureWidth = 0x28;
    public const int TextureHeight = 0x2A;
    public const int TextureLevels = 0x2C;
    public const int TextureAlphaExp = 0x2D;
    public const int TextureFormat = 0x2E;
    public const int TextureColorKey = 0x30;

    /// <summary>
    /// The longest texture name the renderer accepts.
    /// </summary>
    public const int TextureNameMax = 16;

    public const int ClassMask = 0x000F;

    /// <summary>
    /// Bytes of one row of pixels.
    /// </summary>
    public static long RowBytes(HmtPixelClass pixelClass, bool hasAlpha, long width) => pixelClass switch
    {
        HmtPixelClass.Pal16 => (width + 1) / 2,
        HmtPixelClass.Pal256 => width,
        HmtPixelClass.Argb1555 => 2 * width,
        HmtPixelClass.Rgb => (hasAlpha ? 4 : 3) * width,
        HmtPixelClass.I4 => hasAlpha ? width : (width + 1) / 2,
        _ => hasAlpha ? 2 * width : width,
    };

    /// <summary>
    /// Number of palette entries of a class: 16, 256, or 0 for a class without a palette.
    /// </summary>
    public static int PaletteEntries(HmtPixelClass pixelClass) => pixelClass switch
    {
        HmtPixelClass.Pal16 => 16,
        HmtPixelClass.Pal256 => 256,
        _ => 0,
    };

    /// <summary>
    /// Whether a texture of this class and flags has an alpha map.
    /// </summary>
    public static bool HasAlphaMap(HmtPixelClass pixelClass, HmtTextureAttributes flags) =>
        pixelClass is HmtPixelClass.Argb1555 or HmtPixelClass.I4 or HmtPixelClass.I8 &&
        (flags & (HmtTextureAttributes.AlphaMap4 | HmtTextureAttributes.AlphaMap8)) != 0;

    /// <summary>
    /// Number of alpha map values that cover <paramref name="pixels"/> pixels at scale 2^<paramref name="shift"/>.
    /// </summary>
    public static long AlphaMapValues(long pixels, int shift)
    {
        long scale = 1L << shift;
        return (pixels + scale - 1) / scale;
    }

    /// <summary>
    /// Bytes of the alpha map of a texture.
    /// </summary>
    public static long AlphaMapBytes(HmtTextureAttributes flags, long width, long height, int scaleExp)
    {
        int shift = scaleExp & 31;
        long rowBytes = AlphaMapValues(width, shift);
        if ((flags & HmtTextureAttributes.AlphaMap4) != 0)
        {
            rowBytes = (rowBytes + 1) / 2;
        }

        return rowBytes * AlphaMapValues(height, shift);
    }
}
