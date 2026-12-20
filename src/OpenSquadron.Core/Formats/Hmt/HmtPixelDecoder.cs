namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// Converts the pixels of an HMT texture to 8-bit R, G, B, A, following the Direct3D backend's converters
/// (<c>d3d_ConvertPixels_571210</c> in <c>src/libs/engine/hal/d3d/src/d3d_texture.c</c>).
/// </summary>
internal static class HmtPixelDecoder
{
    /// <summary>
    /// Decodes <paramref name="texture"/>; the reader has checked that every block is long enough.
    /// </summary>
    /// <param name="texture">The texture.</param>
    /// <returns>4 bytes per pixel, row by row from the top.</returns>
    public static byte[] Decode(HmtTexture texture)
    {
        int width = texture.Width;
        int height = texture.Height;
        HmtTextureAttributes flags = texture.Flags;
        bool hasAlpha = (flags & HmtTextureAttributes.Alpha) != 0;
        bool colorKey = (flags & HmtTextureAttributes.ColorKey) != 0;
        bool alphaMap = (flags & (HmtTextureAttributes.AlphaMap4 | HmtTextureAttributes.AlphaMap8)) != 0;
        bool intensityAlpha = (flags & HmtTextureAttributes.IntensityAlpha) != 0;
        ReadOnlySpan<byte> pixels = texture.Pixels.Span;
        ReadOnlySpan<byte> palette = texture.Palette.Span;
        int rowBytes = (int)HmtLayout.RowBytes(texture.PixelClass, hasAlpha, width);
        long size = 4L * width * height;
        if (size > Array.MaxLength)
        {
            throw new InvalidOperationException(
                $"Texture {texture.Name}: {width} x {height} pixels do not fit in one RGBA array.");
        }

        var rgba = new byte[size];

        for (int y = 0; y < height; ++y)
        {
            ReadOnlySpan<byte> row = pixels.Slice(y * rowBytes, rowBytes);
            for (int x = 0; x < width; ++x)
            {
                byte r;
                byte g;
                byte b;
                byte a;
                switch (texture.PixelClass)
                {
                    case HmtPixelClass.Pal16:
                    case HmtPixelClass.Pal256:
                        {
                            int index = texture.PixelClass == HmtPixelClass.Pal16 ? Nibble(row, x) : row[x];
                            int entry = index * (hasAlpha ? 4 : 3);
                            r = palette[entry];
                            g = palette[entry + 1];
                            b = palette[entry + 2];
                            a = hasAlpha ? palette[entry + 3] : (byte)0xFF;
                            if (colorKey)
                            {
                                a = KeyAlpha(texture.ColorKey, r, g, b);
                            }

                            break;
                        }

                    case HmtPixelClass.Argb1555:
                        {
                            int word = row[2 * x] | (row[(2 * x) + 1] << 8);
                            r = Expand5(word >> 10);
                            g = Expand5(word >> 5);
                            b = Expand5(word);
                            if (alphaMap)
                            {
                                a = MapAlpha(texture, x, y);
                            }
                            else if (colorKey)
                            {
                                a = KeyAlpha(texture.ColorKey, r, g, b);
                            }
                            else
                            {
                                a = (word & 0x8000) != 0 ? (byte)0xFF : (byte)0;
                            }

                            break;
                        }

                    case HmtPixelClass.Rgb:
                        {
                            int at = x * (hasAlpha ? 4 : 3);
                            r = row[at];
                            g = row[at + 1];
                            b = row[at + 2];
                            a = hasAlpha ? row[at + 3] : colorKey ? KeyAlpha(texture.ColorKey, r, g, b) : (byte)0xFF;
                            break;
                        }

                    case HmtPixelClass.I4:
                        {
                            if (hasAlpha)
                            {
                                // One byte per pixel: intensity in the high nibble, alpha in the low nibble.
                                r = Expand4(row[x] >> 4);
                                a = Expand4(row[x]);
                            }
                            else
                            {
                                r = Expand4(Nibble(row, x));
                                a = IntensityPixelAlpha(texture, r, x, y, intensityAlpha, alphaMap, colorKey);
                            }

                            g = r;
                            b = r;
                            break;
                        }

                    default:
                        {
                            if (hasAlpha)
                            {
                                r = row[2 * x];
                                a = row[(2 * x) + 1];
                            }
                            else
                            {
                                r = row[x];
                                a = IntensityPixelAlpha(texture, r, x, y, intensityAlpha, alphaMap, colorKey);
                            }

                            g = r;
                            b = r;
                            break;
                        }
                }

                int o = 4 * ((y * width) + x);
                rgba[o] = r;
                rgba[o + 1] = g;
                rgba[o + 2] = b;
                rgba[o + 3] = a;
            }
        }

        return rgba;
    }

    /// <summary>
    /// The alpha of an intensity pixel without the alpha flag: the intensity itself, the alpha map, the color
    /// key, or opaque, in the order the renderer tests them.
    /// </summary>
    private static byte IntensityPixelAlpha(
        HmtTexture texture, byte intensity, int x, int y, bool intensityAlpha, bool alphaMap, bool colorKey)
    {
        if (intensityAlpha)
        {
            return intensity;
        }

        if (alphaMap)
        {
            return MapAlpha(texture, x, y);
        }

        return colorKey ? KeyAlpha(texture.ColorKey, intensity, intensity, intensity) : (byte)0xFF;
    }

    /// <summary>
    /// The alpha map value that covers pixel (<paramref name="x"/>, <paramref name="y"/>).
    /// </summary>
    private static byte MapAlpha(HmtTexture texture, int x, int y)
    {
        int shift = texture.AlphaMapScaleExp & 31;
        long valuesPerRow = HmtLayout.AlphaMapValues(texture.Width, shift);
        bool packed = (texture.Flags & HmtTextureAttributes.AlphaMap4) != 0;
        long rowBytes = packed ? (valuesPerRow + 1) / 2 : valuesPerRow;
        long column = (long)x >> shift;
        long rowStart = ((long)y >> shift) * rowBytes;
        ReadOnlySpan<byte> map = texture.AlphaMap.Span;
        if (!packed)
        {
            return map[(int)(rowStart + column)];
        }

        byte pair = map[(int)(rowStart + (column / 2))];
        return Expand4((column & 1) == 0 ? pair >> 4 : pair);
    }

    private static byte KeyAlpha(HmtColor key, byte r, byte g, byte b) =>
        r == key.R && g == key.G && b == key.B ? (byte)0 : (byte)0xFF;

    private static int Nibble(ReadOnlySpan<byte> row, int x) => (x & 1) == 0 ? row[x / 2] >> 4 : row[x / 2] & 0x0F;

    private static byte Expand4(int value) => (byte)((value & 0x0F) * 0x11);

    private static byte Expand5(int value)
    {
        int v = value & 0x1F;
        return (byte)((v << 3) | (v >> 2));
    }
}
