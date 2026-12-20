namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// A texture entry of an HMT file with its name, pixels, palette and alpha map. Engine:
/// <c>struct hmt_texture_entry</c> in <c>src/libs/roguepc/main/object/include/object/hmt.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md#texture-entry">HMT format: texture entry</seealso>
public sealed class HmtTexture
{
    /// <summary>
    /// Gets the texture name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the width in pixels, above 0.
    /// </summary>
    public required int Width { get; init; }

    /// <summary>
    /// Gets the height in pixels, above 0.
    /// </summary>
    public required int Height { get; init; }

    /// <summary>
    /// Gets the stored level count (<c>levelCount</c>); the texture has one level.
    /// </summary>
    public required byte LevelCount { get; init; }

    /// <summary>
    /// Gets the exponent n of the alpha map: one alpha value covers 2^n x 2^n pixels.
    /// </summary>
    public required byte AlphaMapScaleExp { get; init; }

    /// <summary>
    /// Gets how the pixels are stored.
    /// </summary>
    public required HmtPixelClass PixelClass { get; init; }

    /// <summary>
    /// Gets the format flags.
    /// </summary>
    public required HmtTextureAttributes Flags { get; init; }

    /// <summary>
    /// Gets the transparent color; used only with <see cref="HmtTextureAttributes.ColorKey"/>.
    /// </summary>
    public required HmtColor ColorKey { get; init; }

    /// <summary>
    /// Gets the pixels, row by row from the top, without padding between rows.
    /// </summary>
    public required ReadOnlyMemory<byte> Pixels { get; init; }

    /// <summary>
    /// Gets the palette of classes <see cref="HmtPixelClass.Pal16"/> and <see cref="HmtPixelClass.Pal256"/>:
    /// 3 bytes R, G, B per entry, or 4 bytes R, G, B, A with <see cref="HmtTextureAttributes.Alpha"/>; empty for the
    /// other classes.
    /// </summary>
    public required ReadOnlyMemory<byte> Palette { get; init; }

    /// <summary>
    /// Gets the alpha map of classes 2, 4 and 5 with <see cref="HmtTextureAttributes.AlphaMap4"/> or
    /// <see cref="HmtTextureAttributes.AlphaMap8"/>; empty otherwise.
    /// </summary>
    public required ReadOnlyMemory<byte> AlphaMap { get; init; }

    /// <summary>
    /// Decodes the pixels to 8-bit R, G, B, A, as the renderer converts them.
    /// </summary>
    /// <returns><see cref="Width"/> x <see cref="Height"/> pixels of 4 bytes, row by row from the top.</returns>
    /// <remarks>
    /// The alpha value is the one the renderer stores on a device that blends with the source alpha; a device
    /// that blends with the inverse source alpha gets the inverse, which this method does not model. Classes
    /// <see cref="HmtPixelClass.I4"/> and <see cref="HmtPixelClass.I8"/> without an alpha flag, color key or
    /// alpha map are opaque.
    /// </remarks>
    public byte[] DecodeRgba() => HmtPixelDecoder.Decode(this);
}
