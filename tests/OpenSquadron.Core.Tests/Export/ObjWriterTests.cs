using System.Numerics;
using OpenSquadron.Core.Export;
using OpenSquadron.Core.Formats.Hob;
using static OpenSquadron.Core.Tests.Export.ModelSample;

namespace OpenSquadron.Core.Tests.Export;

/// <summary>
/// OBJ and MTL files of <see cref="ObjWriter"/>.
/// </summary>
public class ObjWriterTests
{
    private static string[] Lines(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static (string[] Obj, string[] Mtl) Write(ModelScene scene)
    {
        (string obj, string mtl) = ObjWriter.Write(scene, "ship.mtl", "textures");
        Assert.DoesNotContain('\r', obj);
        return (Lines(obj), Lines(mtl));
    }

    [Fact]
    public void Vertices_are_in_scene_space_with_colors_and_flipped_v()
    {
        ModelScene scene = new ModelSceneBuilder(Materials()).Build(
            Single(Face(
                HobFaceAttributes.Lit | HobFaceAttributes.Uv, Textured, Corner(0, v: 1024), Corner(1), Corner(2))),
            0)!;

        (string[] obj, _) = Write(scene);

        Assert.Equal(
            [
                "# ship",
                "mtllib ship.mtl",
                "o node0",
                "v 0 0 0 0.501961 0.501961 0.501961",
                "v -1 0 0 0.501961 0.501961 0.501961",
                "v -1 -1 0 0.501961 0.501961 0.501961",
                "vn 0 0 1",
                "vn 0 0 1",
                "vn 0 0 1",
                "vt 0 0.75",
                "vt 0 1",
                "vt 0 1",
                "usemtl metal",
                "f 1/1/1 2/2/2 3/3/3",
            ],
            obj);
    }

    [Fact]
    public void Untextured_faces_have_no_texture_coordinates_and_indices_continue()
    {
        ModelScene scene = new ModelSceneBuilder(Materials()).Build(
            Single(
                Face(HobFaceAttributes.Lit, Plain, Corner(0), Corner(1), Corner(2)),
                Face(HobFaceAttributes.None, Plain, Corner(0), Corner(2), Corner(3))),
            0)!;

        (string[] obj, string[] mtl) = Write(scene);

        Assert.Equal(["f 1//1 2//2 3//3", "f 4//4 5//5 6//6"], obj.Where(l => l.StartsWith('f')));
        Assert.DoesNotContain(obj, l => l.StartsWith("vt", StringComparison.Ordinal));
        Assert.Equal(
            ["# ship", "newmtl plain", "Ka 1 1 1", "Kd 1 1 1", "Ks 0 0 0", "illum 1",
                "newmtl plain_unlit", "Ka 1 1 1", "Kd 1 1 1", "Ks 0 0 0", "illum 0"],
            mtl);
    }

    [Fact]
    public void Textured_material_names_its_image()
    {
        ModelScene scene = new ModelSceneBuilder(Materials()).Build(
            Single(Face(HobFaceAttributes.Lit | HobFaceAttributes.Uv, Textured, Corner(0), Corner(1), Corner(2))), 0)!;

        (_, string[] mtl) = Write(scene);

        Assert.Contains("map_Kd textures/hull.png", mtl);
    }

    [Fact]
    public void Mirroring_node_reverses_the_faces_and_keeps_normals_unit()
    {
        var scene = new ModelScene
        {
            Name = "m",
            Nodes =
            [
                new ModelNode
                {
                    Name = "m name",
                    Parent = -1,
                    Scale = new Vector3(-2, 1, 1),
                    Primitives =
                    [
                        new ModelPrimitive
                        {
                            Material = 0,
                            Vertices =
                            [
                                new(Vector3.Zero, Vector3.UnitX, 0, Vector2.Zero),
                                new(Vector3.UnitX, Vector3.UnitX, 0, Vector2.Zero),
                                new(Vector3.UnitY, Vector3.UnitX, 0, Vector2.Zero),
                            ],
                            Indices = [0, 1, 2],
                        },
                    ],
                },
            ],
            Materials =
            [
                new ModelMaterial
                {
                    Name = "a b", Unlit = false, AlphaMode = ModelAlphaMode.Opaque, DoubleSided = false,
                },
            ],
            Textures = [],
        };

        (string[] obj, _) = Write(scene);

        Assert.Contains("o m_name", obj);
        Assert.Contains("usemtl a_b", obj);
        Assert.Contains("v -2 0 0 0 0 0", obj);
        Assert.Contains("vn -1 0 0", obj);
        Assert.Contains("f 1//1 3//3 2//2", obj);
    }
}
