namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// Format flags of a texture: bits 8..15 of its <c>format</c> field. Engine: <c>HMT_TEX_FORMAT_*</c> in
/// <c>src/libs/roguepc/main/object/include/object/hmt.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md#format-flags">HMT format: format flags</seealso>
[Flags]
public enum HmtTextureAttributes : ushort
{
    /// <summary>
    /// No flag set.
    /// </summary>
    None = 0,

    /// <summary>
    /// V coordinates repeat; clear = clamp (<c>HMT_TEX_FORMAT_WRAP_V</c>).
    /// </summary>
    WrapV = 0x0100,

    /// <summary>
    /// U coordinates repeat; clear = clamp (<c>HMT_TEX_FORMAT_WRAP_U</c>).
    /// </summary>
    WrapU = 0x0200,

    /// <summary>
    /// Classes 2, 4 and 5: an 8-bit alpha map in <see cref="HmtTexture.AlphaMap"/> (<c>HMT_TEX_FORMAT_ALPHA_MAP8</c>).
    /// </summary>
    AlphaMap8 = 0x0400,

    /// <summary>
    /// As <see cref="AlphaMap8"/> with 4-bit values, two per byte, high nibble first; takes precedence
    /// (<c>HMT_TEX_FORMAT_ALPHA_MAP4</c>).
    /// </summary>
    AlphaMap4 = 0x0800,

    /// <summary>
    /// One level, whatever the level count says (<c>HMT_TEX_FORMAT_SINGLE_LEVEL</c>).
    /// </summary>
    SingleLevel = 0x1000,

    /// <summary>
    /// Classes 4 and 5: alpha taken from the intensity (<c>HMT_TEX_FORMAT_INTENSITY_ALPHA</c>).
    /// </summary>
    IntensityAlpha = 0x2000,

    /// <summary>
    /// Pixels of the color <see cref="HmtTexture.ColorKey"/> are transparent (<c>HMT_TEX_FORMAT_COLOR_KEY</c>).
    /// </summary>
    ColorKey = 0x4000,

    /// <summary>
    /// The pixels or the palette entries carry alpha (<c>HMT_TEX_FORMAT_ALPHA</c>).
    /// </summary>
    Alpha = 0x8000,
}
