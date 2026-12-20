using System.Numerics;
using System.Text.Json;
using OpenSquadron.Core.Export;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Imaging;
using static OpenSquadron.Core.Tests.Export.ModelSample;

namespace OpenSquadron.Core.Tests.Export;

/// <summary>
/// glTF files of <see cref="GltfWriter"/>, checked by <see cref="GltfCheck"/> and by their content.
/// </summary>
public class GltfWriterTests
{
    private static ModelScene Scene() => new ModelSceneBuilder(Materials()).Build(
        Single(
            Face(HobFaceAttributes.Lit | HobFaceAttributes.Uv, Textured, Corner(0, u: 4096), Corner(1), Corner(2)),
            Face(HobFaceAttributes.TwoSided, Plain, Corner(0), Corner(2), Corner(3)),
            Face(HobFaceAttributes.Lit | HobFaceAttributes.Translucent, Plain, Corner(0), Corner(1), Corner(3))),
        0)!;

    private static ModelMaterial Material(int? texture, ModelAlphaMode alphaMode) =>
        new() { Name = "m", Texture = texture, Unlit = false, AlphaMode = alphaMode, DoubleSided = false };

    private static (JsonElement Root, byte[] Buffer) Write(ModelScene scene)
    {
        (byte[] json, byte[] buffer) = GltfWriter.Write(scene, "ship.bin", "textures");
        return (GltfCheck.Validate(json, buffer), buffer);
    }

    [Fact]
    public void Scene_is_valid_and_has_the_root_rotation()
    {
        (JsonElement root, _) = Write(Scene());

        JsonElement[] nodes = GltfCheck.Array(root, "nodes");
        Assert.Equal(2, nodes.Length);
        Assert.Equal([0f, 0f, 1f, 0f], nodes[0].GetProperty("rotation").EnumerateArray().Select(v => v.GetSingle()));
        Assert.Equal([1], nodes[0].GetProperty("children").EnumerateArray().Select(v => v.GetInt32()));
        Assert.Equal(0, nodes[1].GetProperty("mesh").GetInt32());
        Assert.Equal("ship.bin", GltfCheck.Array(root, "buffers")[0].GetProperty("uri").GetString());
    }

    [Fact]
    public void Materials_carry_texture_alpha_sides_and_unlit()
    {
        (JsonElement root, _) = Write(Scene());

        JsonElement[] materials = GltfCheck.Array(root, "materials");
        Assert.Equal(
            ["metal", "plain_unlit_2s", "plain_blend"], materials.Select(m => m.GetProperty("name").GetString()));
        Assert.Equal(
            0,
            materials[0].GetProperty("pbrMetallicRoughness").GetProperty("baseColorTexture")
                .GetProperty("index").GetInt32());
        Assert.True(materials[1].GetProperty("doubleSided").GetBoolean());
        Assert.True(materials[1].GetProperty("extensions").TryGetProperty("KHR_materials_unlit", out _));
        Assert.Equal("BLEND", materials[2].GetProperty("alphaMode").GetString());
        Assert.False(materials[0].TryGetProperty("alphaMode", out _));

        Assert.Equal("textures/hull.png", GltfCheck.Array(root, "images")[0].GetProperty("uri").GetString());
        JsonElement sampler = GltfCheck.Array(root, "samplers")[0];
        Assert.Equal(10497, sampler.GetProperty("wrapS").GetInt32());
        Assert.Equal(10497, sampler.GetProperty("wrapT").GetInt32());
    }

    [Fact]
    public void Only_textured_primitives_have_texture_coordinates()
    {
        (JsonElement root, byte[] buffer) = Write(Scene());

        JsonElement[] primitives = GltfCheck.Array(GltfCheck.Array(root, "meshes")[0], "primitives");
        Assert.Equal(
            [true, false, false],
            primitives.Select(p => p.GetProperty("attributes").TryGetProperty("TEXCOORD_0", out _)));

        JsonElement[] accessors = GltfCheck.Array(root, "accessors");
        JsonElement[] views = GltfCheck.Array(root, "bufferViews");
        float[] uv = GltfCheck.Floats(
            accessors[primitives[0].GetProperty("attributes").GetProperty("TEXCOORD_0").GetInt32()], views, buffer);
        Assert.Equal(1f, uv[0]);
    }

    [Fact]
    public void Vertex_data_is_written_as_given()
    {
        ModelScene scene = Scene();
        (JsonElement root, byte[] buffer) = Write(scene);

        JsonElement attributes =
            GltfCheck.Array(GltfCheck.Array(root, "meshes")[0], "primitives")[0].GetProperty("attributes");
        JsonElement[] accessors = GltfCheck.Array(root, "accessors");
        JsonElement[] views = GltfCheck.Array(root, "bufferViews");
        float[] positions = GltfCheck.Floats(accessors[attributes.GetProperty("POSITION").GetInt32()], views, buffer);
        IReadOnlyList<ModelVertex> vertices = scene.Nodes[1].Primitives[0].Vertices;
        Assert.Equal(vertices.SelectMany(v => new[] { v.Position.X, v.Position.Y, v.Position.Z }), positions);

        JsonElement color = accessors[attributes.GetProperty("COLOR_0").GetInt32()];
        Assert.Equal(5121, color.GetProperty("componentType").GetInt32());
        Assert.True(color.GetProperty("normalized").GetBoolean());
        int start = views[color.GetProperty("bufferView").GetInt32()].GetProperty("byteOffset").GetInt32();
        Assert.Equal(new byte[] { 128, 128, 128, 255 }, buffer[start..(start + 4)]);
    }

    [Fact]
    public void Scene_without_triangles_has_no_buffer()
    {
        ModelScene scene = new ModelSceneBuilder(Materials()).Build(
            Single(Face(HobFaceAttributes.Hidden, Plain, Corner(0), Corner(1), Corner(2))), 0)!;

        (byte[] json, byte[] buffer) = GltfWriter.Write(scene, "ship.bin", "textures");

        Assert.Empty(buffer);
        JsonElement root = GltfCheck.Validate(json, buffer);
        Assert.False(root.TryGetProperty("buffers", out _));
        Assert.False(root.TryGetProperty("meshes", out _));
    }

    [Fact]
    public void Large_primitive_gets_32_bit_indices()
    {
        const int count = ushort.MaxValue + 3;
        var vertices = new ModelVertex[count];
        for (int i = 0; i < count; ++i)
        {
            vertices[i] = new ModelVertex(new Vector3(i, 0, i % 7), Vector3.UnitY, uint.MaxValue, Vector2.Zero);
        }

        var scene = new ModelScene
        {
            Name = "big",
            Nodes =
            [
                new ModelNode
                {
                    Name = "big",
                    Parent = -1,
                    Primitives =
                    [
                        new ModelPrimitive { Material = 0, Vertices = vertices, Indices = [0, count - 1, 1] },
                    ],
                },
            ],
            Materials = [Material(texture: null, ModelAlphaMode.Opaque)],
            Textures = [],
        };

        (JsonElement root, _) = Write(scene);

        Assert.Equal(5125, GltfCheck.Array(root, "accessors")[^1].GetProperty("componentType").GetInt32());
    }

    [Fact]
    public void Clamped_texture_gets_clamp_sampler_and_mask()
    {
        var scene = new ModelScene
        {
            Name = "s",
            Nodes = [new ModelNode { Name = "s", Parent = -1 }],
            Materials =
            [
                Material(texture: 0, ModelAlphaMode.Mask),
            ],
            Textures =
            [
                new ModelTexture
                {
                    FileName = "t.png", Image = new RgbaImage(1, 1, new byte[4]), RepeatU = false, RepeatV = true,
                },
            ],
        };

        (byte[] json, byte[] buffer) = GltfWriter.Write(scene, "s.bin", "");
        JsonElement root = GltfCheck.Validate(json, buffer);

        Assert.Equal("MASK", GltfCheck.Array(root, "materials")[0].GetProperty("alphaMode").GetString());
        Assert.Equal("t.png", GltfCheck.Array(root, "images")[0].GetProperty("uri").GetString());
        JsonElement sampler = GltfCheck.Array(root, "samplers")[0];
        Assert.Equal(33071, sampler.GetProperty("wrapS").GetInt32());
        Assert.Equal(10497, sampler.GetProperty("wrapT").GetInt32());
    }
}
