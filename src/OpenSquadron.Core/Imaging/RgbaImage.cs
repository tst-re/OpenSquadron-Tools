namespace OpenSquadron.Core.Imaging;

/// <summary>
/// An image of 8-bit R, G, B, A pixels, row by row from the top left corner.
/// </summary>
public sealed class RgbaImage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RgbaImage"/> class.
    /// </summary>
    /// <param name="width">The width in pixels, at least 1.</param>
    /// <param name="height">The height in pixels, at least 1.</param>
    /// <param name="pixels">The pixels: <c>4 * width * height</c> bytes; the image keeps the array.</param>
    /// <exception cref="ArgumentOutOfRangeException">A size is below 1.</exception>
    /// <exception cref="ArgumentException">The array has another length.</exception>
    public RgbaImage(int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.LongLength != 4L * width * height)
        {
            throw new ArgumentException($"{width} x {height} pixels need {4L * width * height} bytes.", nameof(pixels));
        }

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>
    /// Gets the width in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Gets the height in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Gets the pixels: R, G, B, A for each pixel, row by row.
    /// </summary>
    public byte[] Pixels { get; }

    /// <summary>
    /// Gets a value indicating whether any pixel has an alpha below 255.
    /// </summary>
    /// <returns>True when the image is not fully opaque.</returns>
    public bool HasTransparency()
    {
        for (int i = 3; i < Pixels.Length; i += 4)
        {
            if (Pixels[i] != 255)
            {
                return true;
            }
        }

        return false;
    }
}
