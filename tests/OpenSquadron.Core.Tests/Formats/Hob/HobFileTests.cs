using System.Numerics;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Tests.Formats.Hmt;
using static OpenSquadron.Core.Tests.Formats.Hob.HobSample;

namespace OpenSquadron.Core.Tests.Formats.Hob;

/// <summary>
/// The HOB reader on a synthetic file: what it reads, and the same damage the engine's
/// <c>object_CheckHob</c> rejects, with the same reasons (OpenSquadron <c>src/tests/object_model</c>).
/// </summary>
public class HobFileTests
{
    private const string Overlap = "or overlaps another record";

    private static HobFile Read(byte[] hob, int size = Size, int materials = 2) =>
        HobFile.Read(hob.AsSpan(0, size), materials, "test_HOB");

    private static void Rejected(byte[] hob, string reason, int size = Size, int materials = 2)
    {
        var e = Assert.Throws<InvalidDataException>(() => Read(hob, size, materials));
        Assert.Equal($"test_HOB: {reason}.", e.Message);
    }

    [Fact]
    public void Object_tree_meshes_and_tables_are_read()
    {
        byte[] hob = Build();
        BitConverter.GetBytes(2.5f).CopyTo(hob, Anchors + 8);
        hob[Shapes + 1] = 0;
        hob[Shapes] = 1;
        BitConverter.GetBytes(-1f).CopyTo(hob, Shapes + 4);
        Put32(hob, Parts + 4, 0x12345678);
        Put16(hob, Positions + 8, 256);
        Put16(hob, Positions + 10, -512);

        HobFile file = Read(hob);

        Assert.Equal((uint)(Mesh - 4), file.Unknown04);
        HobObject obj = Assert.Single(file.Objects);
        Assert.Equal("ship", obj.Name);
        HobNode node = Assert.Single(obj.Nodes);
        Assert.Equal(Node, node.Offset);
        Assert.Equal(-1, node.ParentIndex);
        Assert.Empty(node.Children);
        HobMesh mesh = Assert.Single(node.Meshes);
        Assert.Equal(Mesh, mesh.Offset);
        Assert.Equal(Size, mesh.EndOffset);
        Assert.Equal(4, mesh.Positions.Count);
        Assert.Equal(new Vector3(1, -2, 0), mesh.Positions[1].ToVector3());
        Assert.Single(mesh.Normals);

        Assert.Equal(2, mesh.Faces.Count);
        HobFace quad = mesh.Faces[0];
        Assert.Equal(HobFaceAttributes.Uv | HobFaceAttributes.Quad | HobFaceAttributes.VertexNormals, quad.Flags);
        Assert.Equal(0, quad.MaterialIndex);
        Assert.Equal([0, 1, 2, 3], quad.Corners.Select(c => (int)c.VertexIndex));
        HobFace triangle = mesh.Faces[1];
        Assert.Equal(1, triangle.MaterialIndex);
        Assert.Equal([3, 2, 1], triangle.Corners.Select(c => (int)c.VertexIndex));

        HobPart part = Assert.Single(obj.Parts);
        Assert.Equal(0, part.NodeIndex);
        Assert.Equal(0x12345678u, part.GraphLinkBits);
        Assert.Equal(0x12, part.Next);
        Assert.Equal(0x0D, part.Previous);
        Assert.Equal(0x05, part.Parent);
        Assert.Equal(0x19, part.FirstChild);
        Assert.Equal(1, obj.PartMeshCount);

        Assert.Equal(4, obj.LodTables.Count);
        Assert.Same(mesh, Assert.Single(Assert.Single(obj.LodTables[0]!.Groups)));
        HobMesh lod1 = Assert.Single(Assert.Single(obj.LodTables[1]!.Groups));
        Assert.Equal(Mesh1, lod1.Offset);
        Assert.Equal(3, Assert.Single(lod1.Faces).Corners.Count);
        Assert.Null(obj.LodTables[2]);
        Assert.Null(obj.LodTables[3]);

        Assert.Equal(new HobPartName("body", 0), Assert.Single(obj.PartNames));
        HobMeshName named = Assert.Single(obj.MeshDirectory);
        Assert.Equal("hull", named.Name);
        Assert.Same(mesh, named.Mesh);
        HobAnchor anchor = Assert.Single(obj.Anchors);
        Assert.Equal("GUN", anchor.Name);
        Assert.Equal(0, anchor.PartIndex);
        Assert.Equal(new Vector3(2.5f, 0, 0), Assert.Single(anchor.Items).Position);
        HobShape shape = Assert.Single(obj.Shapes);
        Assert.Equal(1, shape.ShapeType);
        Assert.Equal(new Vector3(-1, 0, 0), shape.Min);
    }

    [Fact]
    public void Face_blocks_follow_the_layout_word()
    {
        byte[] hob = Build();

        // The quad: one color at 24, UV pairs at 28; the triangle: a color per corner at 24.
        hob[Quad + 24] = 10;
        hob[Quad + 27] = 200;
        Put16(hob, Quad + 28, 4096);
        Put16(hob, Quad + 30, -2048);
        Put16(hob, Quad + 40, 1);
        hob[Triangle + 24 + 4] = 5;
        hob[Triangle + 24 + 8] = 6;

        HobMesh mesh = Read(hob).Objects[0].Nodes[0].Meshes[0];

        HobFace quad = mesh.Faces[0];
        Assert.All(quad.Corners, c => Assert.Equal(new HobColor(10, 0, 0, 200), c.Color));
        Assert.Equal((4096, -2048), (quad.Corners[0].U, quad.Corners[0].V));
        Assert.Equal((1, 0), (quad.Corners[3].U, quad.Corners[3].V));
        HobFace triangle = mesh.Faces[1];
        Assert.Equal([0, 5, 6], triangle.Corners.Select(c => (int)c.Color.R));
        Assert.All(triangle.Corners, c => Assert.Equal((0, 0), (c.U, c.V)));
    }

    [Fact]
    public void Scene_tree_is_read_in_depth_first_order()
    {
        // Root with two children; the first child has a child of its own.
        const int extra = Size;
        byte[] hob = Build();
        int child1 = extra;
        int grandchild = extra + 132;
        int child2 = extra + 264;
        Put32(hob, Node + 0x0C, child1);
        Put32(hob, child1 + 0x00, child2);
        Put32(hob, child1 + 0x0C, grandchild);
        Put32(hob, child1 + 0x4C, 0x0F);

        HobObject obj = Read(hob, extra + (3 * 132)).Objects[0];

        Assert.Equal([Node, child1, grandchild, child2], obj.Nodes.Select(n => n.Offset));
        Assert.Equal([-1, 0, 1, 0], obj.Nodes.Select(n => n.ParentIndex));
        Assert.Equal([1, 3], obj.Nodes[0].Children);
        Assert.Equal([2], obj.Nodes[1].Children);
        Assert.Equal(HobNodeAttributes.Translate | HobNodeAttributes.Scale | HobNodeAttributes.RotateQuaternion |
                     HobNodeAttributes.DoubleTranslate, obj.Nodes[1].Transform.Flags);
    }

    /// <summary>
    /// Two objects: object 0 has a scene node with an empty mesh; object 1 has no scene tree and names object 0's
    /// mesh in its mesh directory. With <paramref name="crossPart"/>, object 1's part table names object 0's node.
    /// </summary>
    private static byte[] TwoObjects(bool crossPart)
    {
        var hob = new byte[520];
        Put16(hob, 0, 2);
        foreach ((int obj, int dir) in new[] { (8, 452), (124, 468) })
        {
            Put32(hob, obj + 0x28, 444);
            Put32(hob, obj + 0x2C, dir);
            Put32(hob, obj + 0x30, 444);
            Put32(hob, obj + 0x58, 448);
            Put32(hob, dir, 376);
            HmtSample.PutText(hob, dir + 4, "hull");
        }

        Put32(hob, 8 + 0x10, 240);
        Put32(hob, 8 + 0x14, 484);
        Put32(hob, 8 + 0x18, 496);
        Put32(hob, 240 + 0x10, 376);
        Put32(hob, 372, 444);
        hob[449] = 0xFF;
        Put16(hob, 484, 1);
        Put32(hob, 484 + 8, 240);
        Put16(hob, 496, 1);
        Put32(hob, 496 + 4, 376);
        if (crossPart)
        {
            Put32(hob, 124 + 0x14, 508);
            Put16(hob, 508, 1);
            Put32(hob, 508 + 8, 240);
        }

        return hob;
    }

    [Fact]
    public void Mesh_named_by_another_object_is_the_same_mesh()
    {
        byte[] hob = TwoObjects(crossPart: false);

        HobFile file = Read(hob, hob.Length);

        HobMesh mesh = Assert.Single(file.Objects[0].Nodes[0].Meshes);
        Assert.Empty(file.Objects[1].Nodes);
        Assert.Same(mesh, Assert.Single(file.Objects[1].MeshDirectory).Mesh);
    }

    [Fact]
    public void Part_node_of_another_object_is_rejected()
    {
        byte[] hob = TwoObjects(crossPart: true);

        Rejected(hob, "part node not in the object's scene tree", hob.Length);
    }

    [Fact]
    public void Truncated_header_is_rejected() => Rejected(Build(), "file shorter than its header", 7);

    [Fact]
    public void Object_count_too_large_is_rejected()
    {
        byte[] hob = Build();
        Put16(hob, 0, 9);
        Rejected(hob, "object table outside the file");
    }

    [Fact]
    public void Truncated_file_is_rejected() => Rejected(Build(), "mesh end outside the file", Size - 4);

    [Fact]
    public void Part_table_too_large_is_rejected()
    {
        byte[] hob = Build();
        Put16(hob, Parts, 200);
        Rejected(hob, $"part table outside the file {Overlap}");
    }

    [Fact]
    public void Part_node_outside_the_tree_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Parts + 8, Size - 100);
        Rejected(hob, "part node not in the scene tree");
    }

    [Fact]
    public void Missing_mesh_directory_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Object0 + 0x2C, 0);
        Rejected(hob, $"mesh directory outside the file {Overlap}");
    }

    [Fact]
    public void Unterminated_mesh_directory_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Object0 + 0x2C, Size - 12);
        Put32(hob, Size - 12, Mesh);
        Rejected(hob, $"mesh directory outside the file {Overlap}");
    }

    [Fact]
    public void Mesh_directory_entry_past_the_end_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, MeshDirectory, Size - 8);
        Rejected(hob, "mesh directory entry not a loaded mesh");
    }

    [Fact]
    public void Part_name_index_too_large_is_rejected()
    {
        byte[] hob = Build();
        hob[PartNames + 9] = 1;
        Rejected(hob, "part index outside the part table");
    }

    [Fact]
    public void Unterminated_part_names_are_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Object0 + 0x28, Size - 4);
        Array.Fill(hob, (byte)'x', Size - 4, 4);
        Rejected(hob, $"part name table outside the file {Overlap}");
    }

    [Fact]
    public void Anchor_items_past_the_end_are_rejected()
    {
        byte[] hob = Build();
        hob[Anchors + 7] = 200;
        Rejected(hob, $"anchor table outside the file {Overlap}");
    }

    [Fact]
    public void Anchor_part_too_large_is_rejected()
    {
        byte[] hob = Build();
        hob[Anchors + 6] = 1;
        Rejected(hob, "part index outside the part table");
    }

    [Fact]
    public void Shape_part_too_large_is_rejected()
    {
        byte[] hob = Build();
        hob[Shapes + 1] = 3;
        Rejected(hob, "part index outside the part table");
    }

    [Fact]
    public void Unterminated_shapes_are_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Object0 + 0x58, Size - 28);
        Rejected(hob, $"shape table outside the file {Overlap}");
    }

    [Fact]
    public void Unterminated_LOD_group_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Object0 + 0x18, Size - 8);
        Put16(hob, Size - 8, 1);
        Put32(hob, Size - 4, Mesh);
        Rejected(hob, $"LOD table outside the file {Overlap}");
    }

    [Fact]
    public void LOD_mesh_also_in_the_scene_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Lod1 + 4, Mesh);
        Rejected(hob, $"mesh outside the file {Overlap}");
    }

    [Theory]
    [InlineData(Object0 + 0x10, Size - 100)]
    [InlineData(Node + 0x00, Node)]
    [InlineData(Node + 0x0C, Node)]
    [InlineData(Node + 0x08, Size)]
    public void Scene_node_outside_the_file_or_in_a_loop_is_rejected(int field, int value)
    {
        byte[] hob = Build();
        Put32(hob, field, value);
        Rejected(hob, $"scene node outside the file {Overlap}");
    }

    [Fact]
    public void Scene_nested_deeper_than_64_levels_is_rejected()
    {
        // A chain of 70 nested nodes under the scene root.
        byte[] hob = Build();
        Put32(hob, Node + 0x0C, Size);
        for (int i = 0, node = Size; i < 70; ++i, node += 132)
        {
            Put32(hob, node + 0x0C, i < 69 ? node + 132 : 0);
        }

        Rejected(hob, "scene nodes nested too deep", Capacity);

        // The root and 63 levels below it are accepted.
        Put32(hob, Size + (62 * 132) + 0x0C, 0);
        Assert.Equal(64, Read(hob, Capacity).Objects[0].Nodes.Count);
    }

    [Fact]
    public void Mesh_before_its_end_word_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Node + 0x10, 2);
        Rejected(hob, $"mesh outside the file {Overlap}");
    }

    [Fact]
    public void Mesh_chain_loop_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Mesh, Mesh);
        Rejected(hob, $"mesh outside the file {Overlap}");
    }

    [Fact]
    public void Next_link_of_a_LOD_mesh_is_not_followed()
    {
        byte[] hob = Build();
        Put32(hob, Mesh1, Size);

        Assert.Single(Assert.Single(Read(hob).Objects[0].LodTables[1]!.Groups));
    }

    [Fact]
    public void Mesh_end_before_the_mesh_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Mesh - 4, Mesh - 8);
        Rejected(hob, "mesh end outside the file");
    }

    [Fact]
    public void Vertex_count_too_large_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Mesh + 0x14, 0x20000000);
        Rejected(hob, "mesh vertex array outside the file");
    }

    [Fact]
    public void Missing_normals_are_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Mesh + 0x28, 0);
        Rejected(hob, "mesh vertex array outside the file");
    }

    [Fact]
    public void Face_chain_loop_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Chain, Chain);
        Rejected(hob, $"face chain outside the file {Overlap}");
    }

    [Fact]
    public void Faces_shared_by_two_chains_are_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Chain + 0x08, Triangle1);
        Rejected(hob, $"face outside the file {Overlap}");
    }

    [Fact]
    public void Face_count_too_large_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Chain + 0x0C, 1000000);
        Assert.Throws<InvalidDataException>(() => Read(hob));
    }

    [Fact]
    public void Face_of_size_zero_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Quad + 4, FaceLayout(28, 20, 24, 12, 0));
        Rejected(hob, $"face outside the file {Overlap}");
    }

    [Fact]
    public void Face_past_the_end_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Chain1 + 0x08, Size - 12);
        Put32(hob, Size - 8, FaceLayout(0, 0, 0, 0, 252));
        Rejected(hob, $"face outside the file {Overlap}");
    }

    [Fact]
    public void Face_material_outside_the_HMT_file_is_rejected() =>
        Rejected(Build(), "face material index outside the material table", materials: 1);

    [Fact]
    public void Face_vertex_index_too_large_is_rejected()
    {
        byte[] hob = Build();
        Put16(hob, Quad + 18, 4);
        Rejected(hob, "face vertex index outside the mesh");
    }

    [Fact]
    public void Normal_index_is_checked_only_in_a_lit_face()
    {
        // Unlit, the normal value is not used; lit, it must name one of the mesh's normals.
        byte[] hob = Build();
        Put16(hob, Quad + 20, 1);
        Assert.Equal(1, Read(hob).Objects[0].Nodes[0].Meshes[0].Faces[0].Corners[0].NormalIndex);

        Put32(hob, Quad, 0x6C);
        Put32(hob, Quad + 4, FaceLayout(28, 12, 24, 12, 44));
        Rejected(hob, "face normal index outside the mesh");
    }

    [Fact]
    public void Face_chain_without_faces_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Chain + 0x08, 0);
        Rejected(hob, "face chain without faces");
    }

    [Fact]
    public void Overlapping_nodes_are_rejected()
    {
        // A sibling 4 bytes on: its links are the first node's links, which the loader has already rebased.
        byte[] hob = Build();
        Put32(hob, Node, Node + 4);
        Put32(hob, Node + 4, Node);
        Assert.Throws<InvalidDataException>(() => Read(hob));
    }

    [Fact]
    public void Zero_end_marker_on_a_zero_link_is_accepted()
    {
        // The end markers of a LOD table may be the zero links of the next record: neither is rewritten. Here the
        // three groups of the LOD 1 table end on the node's next, prev and parent.
        byte[] hob = Build();
        Array.Copy(hob, Lod1, hob, Node - 8, 8);
        Put32(hob, Object0 + 0x1C, Node - 8);
        Put16(hob, Node - 8, 3);

        HobLodTable lod1 = Read(hob).Objects[0].LodTables[1]!;

        Assert.Equal([1, 0, 0], lod1.Groups.Select(g => g.Count));
    }

    [Fact]
    public void Read_word_on_a_rewritten_word_is_rejected()
    {
        // A LOD table whose header is part of the matrix the loader builds.
        byte[] hob = Build();
        Put32(hob, Object0 + 0x1C, Node + 0x1C);
        Rejected(hob, "records overlap");
    }

    [Fact]
    public void Read_table_on_a_rewritten_record_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Object0 + 0x30, Node + 0x1C);
        Rejected(hob, $"anchor table outside the file {Overlap}");
    }

    [Fact]
    public void LOD_0_mesh_not_loaded_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Lod0 + 4, Size - 72);
        Rejected(hob, "LOD 0 mesh not in the scene tree");
    }

    [Fact]
    public void Second_LOD_0_group_is_checked()
    {
        // A LOD 0 table with two groups; the mesh of the second is not loaded.
        byte[] hob = Build();
        Put32(hob, Object0 + 0x18, Size);
        Put16(hob, Size, 2);
        Put32(hob, Size + 4, Mesh);
        Put32(hob, Size + 12, Size + 24);
        Rejected(hob, "LOD 0 mesh not in the scene tree", Size + 100);
    }

    [Fact]
    public void UV_block_outside_the_face_is_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Quad + 4, FaceLayout(32, 20, 24, 12, 44));
        Rejected(hob, "face block outside the face");
    }

    [Fact]
    public void UV_block_of_a_face_without_UV_is_not_checked()
    {
        // Without the UV flag the renderer does not read the UV block, wherever it points.
        byte[] hob = Build();
        Put32(hob, Triangle + 4, FaceLayout(252, 20, 24, 12, 36));

        Assert.Equal(2, Read(hob).Objects[0].Nodes[0].Meshes[0].Faces.Count);
    }

    [Fact]
    public void Corner_normals_outside_the_face_are_rejected()
    {
        // Color with per-corner normals: 4 normals at 40 run past the end of the 44-byte face.
        byte[] hob = Build();
        Put32(hob, Quad, 0x6C);
        Put32(hob, Quad + 4, FaceLayout(28, 40, 24, 12, 44));
        Rejected(hob, "face block outside the face");
    }

    [Fact]
    public void Corner_colors_outside_the_face_are_rejected()
    {
        byte[] hob = Build();
        Put32(hob, Triangle + 4, FaceLayout(0, 20, 28, 12, 36));
        Rejected(hob, "face block outside the face");
    }
}
