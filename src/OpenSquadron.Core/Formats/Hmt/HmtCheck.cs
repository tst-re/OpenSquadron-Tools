using System.Buffers.Binary;

namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// The rules a valid HMT file meets, as the engine's <c>object_CheckHmt</c>
/// (<c>src/libs/roguepc/main/object/src/object_model_check.c</c>) checks them, with the same reasons.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md#constraints">HMT format: constraints</seealso>
internal static class HmtCheck
{
    /// <summary>
    /// Finds the first problem of an HMT file.
    /// </summary>
    /// <param name="data">The whole file.</param>
    /// <returns>The reason, or null when the file is valid.</returns>
    public static string? Check(ReadOnlySpan<byte> data)
    {
        long size = data.Length;
        if (size < HmtLayout.HeaderSize)
        {
            return "file shorter than its header";
        }

        int matCount = U16(data, 0);
        long texSection = U32(data, 4);
        if (!Fits(size, HmtLayout.HeaderSize, (long)HmtLayout.MaterialSize * matCount))
        {
            return "material table outside the file";
        }

        // The loader rewrites the texture section header and entries; they may not cover the header or materials.
        long dataStart = HmtLayout.HeaderSize + ((long)HmtLayout.MaterialSize * matCount);
        int texCount = 0;
        if (texSection != 0)
        {
            if (texSection < dataStart)
            {
                return "texture table overlaps the material table";
            }

            if (!Fits(size, texSection, HmtLayout.TextureSectionHeaderSize))
            {
                return "texture table outside the file";
            }

            texCount = U16(data, texSection);
            if (!Fits(size, texSection, HmtLayout.TextureSectionHeaderSize + ((long)HmtLayout.TextureSize * texCount)))
            {
                return "texture table outside the file";
            }

            dataStart = texSection + HmtLayout.TextureSectionHeaderSize + ((long)HmtLayout.TextureSize * texCount);
        }

        for (int i = 0; i < matCount; ++i)
        {
            long material = HmtLayout.HeaderSize + ((long)HmtLayout.MaterialSize * i);
            if (!HasNul(data, material + HmtLayout.MaterialName, size))
            {
                return "material name outside the file";
            }

            if ((U16(data, material) & (int)HmtMaterialAttributes.Textured) == 0)
            {
                continue;
            }

            int texIdx = U16(data, material + HmtLayout.MaterialTextureIndex);
            if (texIdx >= texCount)
            {
                return "material texture index outside the texture table";
            }

            string? error = CheckTexture(data, TextureEntry(texSection, texIdx), dataStart);
            if (error != null)
            {
                return error;
            }
        }

        return null;
    }

    /// <summary>
    /// File offset of texture entry <paramref name="index"/>.
    /// </summary>
    public static long TextureEntry(long texSection, int index) =>
        texSection + HmtLayout.TextureSectionHeaderSize + ((long)HmtLayout.TextureSize * index);

    /// <summary>
    /// Checks a texture that a material uses; <paramref name="dataStart"/> is the end of the tables, which the
    /// loader rewrites.
    /// </summary>
    private static string? CheckTexture(ReadOnlySpan<byte> data, long tex, long dataStart)
    {
        long size = data.Length;
        long width = U16(data, tex + HmtLayout.TextureWidth);
        long height = U16(data, tex + HmtLayout.TextureHeight);
        int format = U16(data, tex + HmtLayout.TextureFormat);
        var flags = (HmtTextureAttributes)(format & ~HmtLayout.ClassMask);
        int texClass = format & HmtLayout.ClassMask;
        bool hasAlpha = (flags & HmtTextureAttributes.Alpha) != 0;
        int levels = (flags & HmtTextureAttributes.SingleLevel) != 0 ? 1 : data[(int)(tex + HmtLayout.TextureLevels)];

        // The renderer copies the name into a fixed field.
        long name = U32(data, tex + HmtLayout.TextureName);
        if (!InTextureData(size, dataStart, name, 1) || !HasNul(data, name, HmtLayout.TextureNameMax + 1))
        {
            return "texture name outside the file or too long";
        }

        if (width == 0 || height == 0)
        {
            return "texture without pixels";
        }

        if (texClass > (int)HmtPixelClass.I8)
        {
            return "unknown texture pixel class";
        }

        if (levels != 1)
        {
            return "texture with more than one level";
        }

        var pixelClass = (HmtPixelClass)texClass;
        if (!InTextureData(
                size, dataStart, U32(data, tex + HmtLayout.TextureData),
                HmtLayout.RowBytes(pixelClass, hasAlpha, width) * height))
        {
            return "texture pixels outside the texture data";
        }

        int paletteEntries = HmtLayout.PaletteEntries(pixelClass);
        if (paletteEntries != 0 &&
            !InTextureData(
                size, dataStart, U32(data, tex + HmtLayout.TexturePalette), paletteEntries * (hasAlpha ? 4L : 3L)))
        {
            return "texture palette outside the texture data";
        }

        if (HmtLayout.HasAlphaMap(pixelClass, flags) &&
            !InTextureData(
                size, dataStart, U32(data, tex + HmtLayout.TextureData + 4),
                HmtLayout.AlphaMapBytes(flags, width, height, data[(int)(tex + HmtLayout.TextureAlphaExp)])))
        {
            return "texture alpha map outside the texture data";
        }

        return null;
    }

    /// <summary>
    /// Whether a block of <paramref name="length"/> bytes at <paramref name="offset"/> lies between
    /// <paramref name="dataStart"/> and the end of the file.
    /// </summary>
    private static bool InTextureData(long size, long dataStart, long offset, long length) =>
        offset != 0 && offset >= dataStart && Fits(size, offset, length);

    /// <summary>
    /// Whether [offset, offset + length) lies inside a file of <paramref name="size"/> bytes.
    /// </summary>
    public static bool Fits(long size, long offset, long length) =>
        offset >= 0 && length >= 0 && offset <= size && length <= size - offset;

    /// <summary>
    /// Whether a NUL follows <paramref name="offset"/> inside the file, within <paramref name="maxLength"/> bytes.
    /// </summary>
    public static bool HasNul(ReadOnlySpan<byte> data, long offset, long maxLength)
    {
        if (offset < 0 || offset >= data.Length)
        {
            return false;
        }

        int length = (int)Math.Min(data.Length - offset, maxLength);
        return data.Slice((int)offset, length).Contains((byte)0);
    }

    public static int U16(ReadOnlySpan<byte> data, long offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(data[(int)offset..]);

    public static long U32(ReadOnlySpan<byte> data, long offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data[(int)offset..]);
}
