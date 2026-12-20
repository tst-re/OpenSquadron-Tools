namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// How a texture stores its pixels: bits 0..3 of its <c>format</c> field. Engine: <c>HMT_TEX_CLASS_*</c> in
/// <c>src/libs/roguepc/main/object/include/object/hmt.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md#pixel-classes">HMT format: pixel classes</seealso>
public enum HmtPixelClass
{
    /// <summary>
    /// 4-bit index into a 16-entry palette, high nibble first (<c>HMT_TEX_CLASS_PAL16</c>).
    /// </summary>
    Pal16 = 0,

    /// <summary>
    /// 8-bit index into a 256-entry palette (<c>HMT_TEX_CLASS_PAL256</c>).
    /// </summary>
    Pal256 = 1,

    /// <summary>
    /// 16-bit A1 R5 G5 B5, alpha in bit 15 (<c>HMT_TEX_CLASS_ARGB1555</c>).
    /// </summary>
    Argb1555 = 2,

    /// <summary>
    /// 3 bytes R, G, B; 4 bytes R, G, B, A with <see cref="HmtTextureAttributes.Alpha"/> (<c>HMT_TEX_CLASS_RGB</c>).
    /// </summary>
    Rgb = 3,

    /// <summary>
    /// 4-bit intensity; 8 bits intensity (high nibble) and alpha (low nibble) with
    /// <see cref="HmtTextureAttributes.Alpha"/> (<c>HMT_TEX_CLASS_I4</c>).
    /// </summary>
    I4 = 4,

    /// <summary>
    /// 8-bit intensity; 16 bits intensity and alpha bytes with <see cref="HmtTextureAttributes.Alpha"/>
    /// (<c>HMT_TEX_CLASS_I8</c>).
    /// </summary>
    I8 = 5,
}
