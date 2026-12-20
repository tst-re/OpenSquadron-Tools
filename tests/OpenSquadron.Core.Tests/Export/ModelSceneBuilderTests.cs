using System.Numerics;
using OpenSquadron.Core.Export;
using OpenSquadron.Core.Formats.Hmt;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Tests.Formats.Hmt;
using static OpenSquadron.Core.Tests.Export.ModelSample;

namespace OpenSquadron.Core.Tests.Export;

/// <summary>
/// The mapping of HOB objects to <see cref="ModelScene"/>: axes, winding, normals, materials, transforms, levels
/// of detail and anchors.
/// </summary>
public class ModelSceneBuilderTests
{
    private const HobFaceAttributes Lit = HobFaceAttributes.Lit;

    private static ModelScene Build(HobObject hob, int lod = 0, HmtFile? materials = null) =>
        new ModelSceneBuilder(materials ?? Materials()).Build(hob, lod)!;

    private static Vector3[] TrianglePositions(ModelPrimitive primitive) =>
        [.. primitive.Indices.Select(i => primitive.Vertices[i].Position)];

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < 1e-4f, $"Expected {expected}, got {actual}.");

    [Fact]
    public void Root_turns_the_game_axes_by_180_degrees_about_z()
    {
        ModelScene scene = Build(Single(Face(Lit, Plain, Corner(0), Corner(1), Corner(2))));

        ModelNode root = scene.Nodes[0];
        Assert.Equal("ship", root.Name);
        Assert.Equal(-1, root.Parent);
        Near(new Vector3(-1, -2, 3), Vector3.Transform(new Vector3(1, 2, 3), root.ToMatrix()));
        Assert.Equal(0, scene.Nodes[1].Parent);
    }

    [Fact]
    public void Triangle_keeps_the_stored_order_and_faces_against_the_stored_normal()
    {
        ModelScene scene = Build(Single(Face(Lit, Plain, Corner(0), Corner(1), Corner(2))));

        ModelPrimitive primitive = scene.Nodes[1].Primitives[0];
        Vector3[] p = TrianglePositions(primitive);
        Assert.Equal([new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0)], p);

        // Counter-clockwise around the exported normal, +Z: the stored normal, -Z, negated.
        Vector3 front = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
        Assert.All(primitive.Vertices, v => Assert.True(Vector3.Dot(front, v.Normal) > 0));
    }

    [Fact]
    public void Quad_becomes_two_triangles_sharing_its_corners()
    {
        ModelScene scene = Build(Single(
            Face(Lit | HobFaceAttributes.Quad, Plain, Corner(0), Corner(1), Corner(2), Corner(3))));

        ModelPrimitive primitive = scene.Nodes[1].Primitives[0];
        Assert.Equal(4, primitive.Vertices.Count);
        Assert.Equal(
            [
                new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0),
                new Vector3(0, 0, 0), new Vector3(1, 1, 0), new Vector3(0, 1, 0),
            ],
            TrianglePositions(primitive));
    }

    [Fact]
    public void Hidden_faces_are_left_out()
    {
        ModelScene scene = Build(Single(Face(Lit | HobFaceAttributes.Hidden, Plain, Corner(0), Corner(1), Corner(2))));

        Assert.Empty(scene.Nodes[1].Primitives);
        Assert.Empty(scene.Materials);
    }

    [Fact]
    public void Lit_faces_use_the_stored_normal_negated_and_normalized_and_unlit_faces_their_plane()
    {
        ModelScene lit = Build(Single(Face(Lit, Plain, Corner(0, 1), Corner(1, 1), Corner(2, 1))));
        ModelScene unlit = Build(Single(Face(HobFaceAttributes.None, Plain, Corner(0, 1), Corner(1, 1), Corner(2, 1))));

        Assert.All(lit.Nodes[1].Primitives[0].Vertices, v => Near(-Vector3.UnitZ, v.Normal));
        Assert.All(unlit.Nodes[1].Primitives[0].Vertices, v => Near(Vector3.UnitZ, v.Normal));
    }

    [Fact]
    public void Corners_keep_their_color_and_uv()
    {
        var red = new HobColor(255, 0, 0, 128);
        ModelScene scene = Build(Single(Face(
            Lit | HobFaceAttributes.Uv,
            Textured,
            Corner(0, u: 2048, v: 4096, color: red),
            Corner(1),
            Corner(2))));

        ModelVertex first = scene.Nodes[1].Primitives[0].Vertices[0];
        Assert.Equal(new Vector2(0.5f, 1f), first.Uv);
        Assert.Equal(ModelVertex.PackColor(255, 0, 0, 128), first.Color);
    }

    [Fact]
    public void Face_flags_give_material_variants()
    {
        ModelScene scene = Build(Single(
            Face(Lit, Plain, Corner(0), Corner(1), Corner(2)),
            Face(HobFaceAttributes.None, Plain, Corner(0), Corner(1), Corner(2)),
            Face(Lit | HobFaceAttributes.Translucent, Plain, Corner(0), Corner(1), Corner(2)),
            Face(Lit | HobFaceAttributes.TwoSided, Plain, Corner(0), Corner(1), Corner(2)),
            Face(Lit, Plain, Corner(0), Corner(2), Corner(3))));

        Assert.Equal(["plain", "plain_unlit", "plain_blend", "plain_2s"], scene.Materials.Select(m => m.Name));
        Assert.Equal([false, true, false, false], scene.Materials.Select(m => m.Unlit));
        Assert.Equal(
            [ModelAlphaMode.Opaque, ModelAlphaMode.Opaque, ModelAlphaMode.Blend, ModelAlphaMode.Opaque],
            scene.Materials.Select(m => m.AlphaMode));
        Assert.Equal([false, false, false, true], scene.Materials.Select(m => m.DoubleSided));
        Assert.Equal(4, scene.Nodes[1].Primitives.Count);
        Assert.Equal(6, scene.Nodes[1].Primitives[0].Indices.Count);
        Assert.All(scene.Materials, m => Assert.Null(m.Texture));
    }

    [Fact]
    public void Textured_material_gets_its_texture_decoded_once()
    {
        var builder = new ModelSceneBuilder(Materials());
        HobObject hob = Single(Face(Lit | HobFaceAttributes.Uv, Textured, Corner(0), Corner(1), Corner(2)));

        ModelScene first = builder.Build(hob, 0)!;
        ModelScene second = builder.Build(hob, 0)!;

        ModelTexture texture = Assert.Single(first.Textures);
        Assert.Equal(0, first.Materials[0].Texture);
        Assert.Equal("hull.png", texture.FileName);
        Assert.Equal((4, 4), (texture.Image.Width, texture.Image.Height));
        Assert.True(texture.RepeatU);
        Assert.True(texture.RepeatV);
        Assert.Equal(ModelAlphaMode.Opaque, first.Materials[0].AlphaMode);
        Assert.Same(texture, second.Textures[0]);
    }

    [Fact]
    public void Texture_with_transparent_pixels_gives_alpha_mask()
    {
        byte[] hmt = HmtSample.Build();
        HmtSample.Put16(hmt, HmtSample.Texture0 + 0x2E, 0x4000);
        hmt[HmtSample.Texture0 + 0x30] = 0;
        hmt[HmtSample.Texture0 + 0x31] = 1;
        hmt[HmtSample.Texture0 + 0x32] = 2;
        HmtFile materials = HmtFile.Read(hmt, "key_HMT");

        ModelScene scene = Build(
            Single(Face(Lit | HobFaceAttributes.Uv, Textured, Corner(0), Corner(1), Corner(2))), materials: materials);

        Assert.Equal(ModelAlphaMode.Mask, scene.Materials[0].AlphaMode);
        Assert.False(scene.Textures[0].RepeatU);
    }

    [Fact]
    public void Node_transform_equals_the_engine_matrix()
    {
        var transform = new HobNodeTransform
        {
            Flags = HobNodeAttributes.Translate | HobNodeAttributes.Scale | HobNodeAttributes.RotateQuaternion |
                HobNodeAttributes.DoubleTranslate,
            Translate = new Vector3(1, -2, 3),
            Scale = new Vector3(2, 0.5f, 3),
            Rotation = new Quaternion(0.2f, -0.4f, 0.6f, 1.8f),
            AltTranslate = new Vector3(-5, 6, 7),
        };
        ModelScene scene = Build(Object([Node(-1, [], transform, Mesh())]));

        ModelNode node = scene.Nodes[1];
        Assert.Equal(1f, node.Rotation.Length(), 5);
        foreach (Vector3 p in (Vector3[])[Vector3.Zero, new(1, 2, 3), new(-4, 0.5f, 9)])
        {
            Near(transform.Apply(p), Vector3.Transform(p, node.ToMatrix()));
        }
    }

    [Fact]
    public void Rotation_without_its_flag_is_the_identity()
    {
        var transform = new HobNodeTransform
        {
            Flags = HobNodeAttributes.None,
            Translate = Vector3.One,
            Scale = new Vector3(2),
            Rotation = new Quaternion(1, 0, 0, 0),
            AltTranslate = Vector3.One,
        };
        ModelNode node = Build(Object([Node(-1, [], transform, Mesh())])).Nodes[1];

        Assert.Equal(Quaternion.Identity, node.Rotation);
        Assert.Equal(Vector3.One, node.Scale);
        Assert.Equal(Vector3.Zero, node.Translation);
    }

    [Fact]
    public void Nodes_keep_the_tree_and_take_the_part_names()
    {
        HobObject hob = Object(
            [Node(-1, [1], null, Mesh()), Node(0, [], null, Mesh())],
            partNames: [new HobPartName("wing", 1)]);

        ModelScene scene = Build(hob);

        Assert.Equal(["ship", "node0", "wing"], scene.Nodes.Select(n => n.Name));
        Assert.Equal([-1, 0, 1], scene.Nodes.Select(n => n.Parent));
    }

    [Fact]
    public void Higher_level_takes_the_meshes_of_its_table_per_part()
    {
        HobMesh low = Mesh(Face(Lit, Plain, Corner(0), Corner(1), Corner(2)));
        var lods = new HobLodTable?[4];
        lods[1] = new HobLodTable { MeshCount = 1, Groups = [[], [low]] };
        HobObject hob = Object(
            [Node(-1, [1], null, Mesh(Face(Lit, Textured, Corner(0), Corner(1), Corner(2)))), Node(0, [], null)],
            lods);

        ModelScene level1 = Build(hob, 1);

        Assert.Empty(level1.Nodes[1].Primitives);
        Assert.Equal("plain", level1.Materials[Assert.Single(level1.Nodes[2].Primitives).Material].Name);
        Assert.Null(new ModelSceneBuilder(Materials()).Build(hob, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ModelSceneBuilder(Materials()).Build(hob, 4));
    }

    [Fact]
    public void Object_without_nodes_has_no_scene()
    {
        Assert.Null(new ModelSceneBuilder(Materials()).Build(Object([]), 0));
    }

    [Fact]
    public void Anchors_become_empty_child_nodes_of_their_part()
    {
        var item = new HobAnchorItem(new Vector3(1, 2, 3), Vector3.UnitX, Vector3.UnitY);
        HobObject hob = Object(
            [Node(-1, [1], null, Mesh()), Node(0, [], null)],
            anchors:
            [
                new HobAnchor("GUN", 1, [item]),
                new HobAnchor("EXH", 0, [item, item with { Position = Vector3.One }]),
                new HobAnchor("BAD", 7, [item]),
            ]);

        ModelScene scene = Build(hob);

        Assert.Equal(
            ["anchor:GUN", "anchor:EXH:0", "anchor:EXH:1"],
            scene.Nodes.Skip(3).Select(n => n.Name));
        Assert.Equal([2, 1, 1], scene.Nodes.Skip(3).Select(n => n.Parent));
        Assert.Equal(new Vector3(1, 2, 3), scene.Nodes[3].Translation);
        Assert.All(scene.Nodes.Skip(3), n => Assert.Empty(n.Primitives));
    }

    [Theory]
    [InlineData("hull", "hull")]
    [InlineData("a b/c\\d:e", "a_b_c_d_e")]
    [InlineData("..x..", "x")]
    [InlineData("", "_")]
    [InlineData("\u00e9t\u00e9", "_t_")]
    public void Safe_file_name_keeps_letters_digits_and_a_few_marks(string name, string expected)
    {
        Assert.Equal(expected, ModelSceneBuilder.SafeFileName(name));
    }
}
