using System.Buffers.Binary;
using System.Text;

namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// An HMT file: the materials and textures of one model (<c>&lt;model&gt;_HMT</c>). Engine: <c>struct hmt_root</c>
/// in <c>src/libs/roguepc/main/object/include/object/hmt.h</c>, read by <c>object_LoadModel_46FA6C</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md"/>
public sealed class HmtFile
{
    private HmtFile(IReadOnlyList<HmtMaterial> materials, IReadOnlyList<HmtTexture?> textures)
    {
        Materials = materials;
        Textures = textures;
    }

    /// <summary>
    /// Gets the materials, in stored order; the faces of the model's HOB file index them. Empty when the model
    /// has no materials: the engine then does not read its HOB file.
    /// </summary>
    public IReadOnlyList<HmtMaterial> Materials { get; }

    /// <summary>
    /// Gets the texture entries, in stored order. An entry that no material uses is null: the engine never
    /// reads it, so its fields need not be valid.
    /// </summary>
    public IReadOnlyList<HmtTexture?> Textures { get; }

    /// <summary>
    /// Reads an HMT file and checks it as the engine's model loader does.
    /// </summary>
    /// <param name="data">The whole file.</param>
    /// <param name="source">What the bytes are, for error messages, for example the resource name.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidDataException">
    /// The file breaks a rule of the format; the message names <paramref name="source"/> and the first problem,
    /// with the reason the engine's loader logs.
    /// </exception>
    public static HmtFile Read(ReadOnlySpan<byte> data, string source)
    {
        string? error = HmtCheck.Check(data);
        if (error != null)
        {
            throw new InvalidDataException($"{source}: {error}.");
        }

        int matCount = HmtCheck.U16(data, 0);
        long texSection = HmtCheck.U32(data, 4);
        int texCount = texSection != 0 ? HmtCheck.U16(data, texSection) : 0;

        var materials = new HmtMaterial[matCount];
        var textures = new HmtTexture?[texCount];
        for (int i = 0; i < matCount; ++i)
        {
            int at = HmtLayout.HeaderSize + (HmtLayout.MaterialSize * i);
            var flags = (HmtMaterialAttributes)HmtCheck.U16(data, at);
            ushort texIdx = (ushort)HmtCheck.U16(data, at + HmtLayout.MaterialTextureIndex);
            bool textured = (flags & HmtMaterialAttributes.Textured) != 0;
            materials[i] = new HmtMaterial
            {
                Name = ReadName(data, at + HmtLayout.MaterialName),
                Flags = flags,
                TextureIndex = textured ? texIdx : null,
                TextureIndexField = texIdx,
                Ambient = BinaryPrimitives.ReadSingleLittleEndian(data[(at + HmtLayout.MaterialAmbient)..]),
                Diffuse = BinaryPrimitives.ReadSingleLittleEndian(data[(at + HmtLayout.MaterialDiffuse)..]),
                Specular = BinaryPrimitives.ReadSingleLittleEndian(data[(at + HmtLayout.MaterialSpecular)..]),
                Shininess = data[at + HmtLayout.MaterialShininess],
            };
            if (textured)
            {
                textures[texIdx] ??= ReadTexture(data, HmtCheck.TextureEntry(texSection, texIdx));
            }
        }

        return new HmtFile(materials, textures);
    }

    /// <summary>
    /// Reads a texture entry that the check has accepted.
    /// </summary>
    private static HmtTexture ReadTexture(ReadOnlySpan<byte> data, long tex)
    {
        int width = HmtCheck.U16(data, tex + HmtLayout.TextureWidth);
        int height = HmtCheck.U16(data, tex + HmtLayout.TextureHeight);
        int format = HmtCheck.U16(data, tex + HmtLayout.TextureFormat);
        var pixelClass = (HmtPixelClass)(format & HmtLayout.ClassMask);
        var flags = (HmtTextureAttributes)(format & ~HmtLayout.ClassMask);
        bool hasAlpha = (flags & HmtTextureAttributes.Alpha) != 0;
        byte alphaExp = data[(int)(tex + HmtLayout.TextureAlphaExp)];
        int key = (int)(tex + HmtLayout.TextureColorKey);

        byte[] palette = [];
        int paletteEntries = HmtLayout.PaletteEntries(pixelClass);
        if (paletteEntries != 0)
        {
            palette = Block(
                data, HmtCheck.U32(data, tex + HmtLayout.TexturePalette), paletteEntries * (hasAlpha ? 4 : 3));
        }

        byte[] alphaMap = [];
        if (HmtLayout.HasAlphaMap(pixelClass, flags))
        {
            alphaMap = Block(
                data, HmtCheck.U32(data, tex + HmtLayout.TextureData + 4),
                HmtLayout.AlphaMapBytes(flags, width, height, alphaExp));
        }

        return new HmtTexture
        {
            Name = ReadName(data, HmtCheck.U32(data, tex + HmtLayout.TextureName)),
            Width = width,
            Height = height,
            LevelCount = data[(int)(tex + HmtLayout.TextureLevels)],
            AlphaMapScaleExp = alphaExp,
            PixelClass = pixelClass,
            Flags = flags,
            ColorKey = new HmtColor(data[key], data[key + 1], data[key + 2], data[key + 3]),
            Pixels = Block(
                data, HmtCheck.U32(data, tex + HmtLayout.TextureData),
                HmtLayout.RowBytes(pixelClass, hasAlpha, width) * height),
            Palette = palette,
            AlphaMap = alphaMap,
        };
    }

    private static byte[] Block(ReadOnlySpan<byte> data, long offset, long length) =>
        data.Slice((int)offset, (int)length).ToArray();

    /// <summary>
    /// Reads a NUL-terminated name that the check has found inside the file, one character per byte.
    /// </summary>
    private static string ReadName(ReadOnlySpan<byte> data, long offset)
    {
        ReadOnlySpan<byte> rest = data[(int)offset..];
        return Encoding.Latin1.GetString(rest[..rest.IndexOf((byte)0)]);
    }
}
