using OpenSquadron.Core.Formats.Hmt;
using static OpenSquadron.Core.Tests.Formats.Hmt.HmtSample;

namespace OpenSquadron.Core.Tests.Formats.Hmt;

/// <summary>
/// The HMT reader on a synthetic file: what it reads, and the same damage the engine's
/// <c>object_CheckHmt</c> rejects, with the same reasons (OpenSquadron <c>src/tests/object_model</c>).
/// </summary>
public class HmtFileTests
{
    private static HmtFile Read(byte[] hmt, int size = Size) => HmtFile.Read(hmt.AsSpan(0, size), "test_HMT");

    private static void Rejected(byte[] hmt, string reason, int size = Size)
    {
        var e = Assert.Throws<InvalidDataException>(() => Read(hmt, size));
        Assert.Equal($"test_HMT: {reason}.", e.Message);
    }

    [Fact]
    public void Materials_and_the_used_texture_are_read()
    {
        HmtFile file = Read(Build());

        Assert.Equal(2, file.Materials.Count);
        HmtMaterial metal = file.Materials[0];
        Assert.Equal("metal", metal.Name);
        Assert.Equal(HmtMaterialAttributes.Textured, metal.Flags);
        Assert.Equal(0, metal.TextureIndex);
        Assert.Equal(0.5f, metal.Ambient);
        Assert.Equal(1.0f, metal.Diffuse);
        Assert.Equal(0f, metal.Specular);
        Assert.Equal(10, metal.Shininess);
        HmtMaterial plain = file.Materials[1];
        Assert.Equal("plain", plain.Name);
        Assert.Equal(HmtMaterialAttributes.Unknown02, plain.Flags);
        Assert.Null(plain.TextureIndex);
        Assert.Equal(7, plain.TextureIndexField);

        HmtTexture texture = Assert.Single(file.Textures)!;
        Assert.Equal("hull", texture.Name);
        Assert.Equal((4, 4), (texture.Width, texture.Height));
        Assert.Equal(HmtPixelClass.Pal16, texture.PixelClass);
        Assert.Equal(HmtTextureAttributes.WrapU | HmtTextureAttributes.WrapV, texture.Flags);
        Assert.Equal(new HmtColor(9, 8, 7, 6), texture.ColorKey);
        Assert.Equal(8, texture.Pixels.Length);
        Assert.Equal(48, texture.Palette.Length);
        Assert.True(texture.AlphaMap.IsEmpty);
    }

    [Fact]
    public void Texture_no_material_uses_is_null()
    {
        byte[] hmt = Build();
        Put16(hmt, Material0, 0);
        Put32(hmt, Texture0 + 0x24, 0);

        HmtFile file = Read(hmt);

        Assert.Null(Assert.Single(file.Textures));
    }

    [Fact]
    public void Untextured_materials_without_textures_are_accepted()
    {
        byte[] hmt = Build();
        Put32(hmt, 4, 0);
        Put16(hmt, Material0, 0);

        Assert.Empty(Read(hmt).Textures);
    }

    [Fact]
    public void File_without_materials_is_accepted()
    {
        byte[] hmt = new byte[8];

        HmtFile file = Read(hmt, 8);

        Assert.Empty(file.Materials);
        Assert.Empty(file.Textures);
    }

    [Fact]
    public void Truncated_header_is_rejected() => Rejected(Build(), "file shorter than its header", 7);

    [Fact]
    public void Material_count_too_large_is_rejected()
    {
        byte[] hmt = Build();
        Put16(hmt, 0, 0xFFFF);
        Rejected(hmt, "material table outside the file");
    }

    [Fact]
    public void Material_name_without_nul_is_rejected()
    {
        byte[] hmt = Build();
        Put32(hmt, 4, 0);
        Put16(hmt, Material0, 0);
        Array.Fill(hmt, (byte)'A', Material1 + 0x14, 16);
        Rejected(hmt, "material name outside the file", TextureSection);
    }

    [Theory]
    [InlineData(Size - 2)]
    [InlineData(-1)]
    public void Texture_section_past_the_end_is_rejected(long offset)
    {
        byte[] hmt = Build();
        Put32(hmt, 4, offset);
        Rejected(hmt, "texture table outside the file");
    }

    [Fact]
    public void Texture_count_too_large_is_rejected()
    {
        byte[] hmt = Build();
        Put16(hmt, TextureSection, 100);
        Rejected(hmt, "texture table outside the file");
    }

    [Fact]
    public void Texture_index_too_large_is_rejected()
    {
        byte[] hmt = Build();
        Put16(hmt, Material0 + 2, 1);
        Rejected(hmt, "material texture index outside the texture table");
    }

    [Fact]
    public void Textured_material_without_textures_is_rejected()
    {
        byte[] hmt = Build();
        Put32(hmt, 4, 0);
        Rejected(hmt, "material texture index outside the texture table");
    }

    [Fact]
    public void Texture_table_over_the_materials_is_rejected()
    {
        byte[] hmt = Build();
        Put32(hmt, 4, 4);
        Rejected(hmt, "texture table overlaps the material table");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Size)]
    [InlineData(Texture0)]
    public void Texture_name_outside_the_texture_data_is_rejected(long offset)
    {
        byte[] hmt = Build();
        Put32(hmt, Texture0 + 0x24, offset);
        Rejected(hmt, "texture name outside the file or too long");
    }

    [Fact]
    public void Texture_name_of_17_characters_is_rejected()
    {
        byte[] hmt = Build();
        PutText(hmt, Name, "abcdefghijklmnop");
        Assert.Equal("abcdefghijklmnop", Read(hmt).Textures[0]!.Name);

        hmt[Name + 16] = (byte)'q';
        Rejected(hmt, "texture name outside the file or too long");
    }

    [Fact]
    public void Pixels_in_the_tables_are_rejected()
    {
        byte[] hmt = Build();
        Put32(hmt, Texture0, Texture0);
        Rejected(hmt, "texture pixels outside the texture data");
    }

    [Fact]
    public void Texture_without_pixels_is_rejected()
    {
        byte[] hmt = Build();
        Put16(hmt, Texture0 + 0x28, 0);
        Rejected(hmt, "texture without pixels");
    }

    [Fact]
    public void Unknown_pixel_class_is_rejected()
    {
        byte[] hmt = Build();
        Put16(hmt, Texture0 + 0x2E, 0x0306);
        Rejected(hmt, "unknown texture pixel class");
    }

    [Fact]
    public void Several_levels_are_rejected_unless_forced_to_one()
    {
        byte[] hmt = Build();
        hmt[Texture0 + 0x2C] = 2;
        Rejected(hmt, "texture with more than one level");

        Put16(hmt, Texture0 + 0x2E, 0x1300);
        Assert.Equal(2, Read(hmt).Textures[0]!.LevelCount);
    }

    [Fact]
    public void Pixels_past_the_end_are_rejected()
    {
        byte[] hmt = Build();
        Put16(hmt, Texture0 + 0x28, 64);
        Rejected(hmt, "texture pixels outside the texture data");
    }

    [Fact]
    public void Pixel_size_follows_the_class()
    {
        // 4 x 4 RGB needs 48 bytes from 200, RGBA 64 bytes: both fit in 72; 5 x 5 RGBA (100) does not.
        byte[] hmt = Build();
        Put16(hmt, Texture0 + 0x2E, 0x0303);
        Assert.Equal(48, Read(hmt).Textures[0]!.Pixels.Length);
        Put16(hmt, Texture0 + 0x2E, 0x8303);
        Assert.Equal(64, Read(hmt).Textures[0]!.Pixels.Length);
        Put16(hmt, Texture0 + 0x28, 5);
        Put16(hmt, Texture0 + 0x2A, 5);
        Rejected(hmt, "texture pixels outside the texture data");
    }

    [Fact]
    public void Missing_palette_is_rejected()
    {
        byte[] hmt = Build();
        Put32(hmt, Texture0 + 0x20, 0);
        Rejected(hmt, "texture palette outside the texture data");
    }

    [Fact]
    public void Palette_past_the_end_is_rejected()
    {
        // 16 RGB entries fit at 224; 16 RGBA entries (alpha flag) do not.
        byte[] hmt = Build();
        Put32(hmt, Texture0 + 0x20, Size - 48);
        Assert.Equal(48, Read(hmt).Textures[0]!.Palette.Length);
        Put16(hmt, Texture0 + 0x2E, 0x8300);
        Rejected(hmt, "texture palette outside the texture data");
    }

    [Fact]
    public void Alpha_map_is_checked()
    {
        // 4 x 4 ARGB1555 (32 bytes) with an 8-bit alpha map at scale 2: 2 x 2 bytes.
        byte[] hmt = Build();
        Put16(hmt, Texture0 + 0x2E, 0x0702);
        Put32(hmt, Texture0 + 0x04, Size - 4);
        Assert.Equal(4, Read(hmt).Textures[0]!.AlphaMap.Length);
        Put32(hmt, Texture0 + 0x04, Size - 3);
        Rejected(hmt, "texture alpha map outside the texture data");
        Put32(hmt, Texture0 + 0x04, 0);
        Rejected(hmt, "texture alpha map outside the texture data");
    }

    [Fact]
    public void Packed_alpha_map_is_checked()
    {
        // 4 x 4 ARGB1555 with a 4-bit alpha map at scale 1: 2 bytes per row, 4 rows.
        byte[] hmt = Build();
        Put16(hmt, Texture0 + 0x2E, 0x0B02);
        hmt[Texture0 + 0x2D] = 0;
        Put32(hmt, Texture0 + 0x04, Size - 8);
        Assert.Equal(8, Read(hmt).Textures[0]!.AlphaMap.Length);
        Put32(hmt, Texture0 + 0x04, Size - 7);
        Rejected(hmt, "texture alpha map outside the texture data");
    }
}
