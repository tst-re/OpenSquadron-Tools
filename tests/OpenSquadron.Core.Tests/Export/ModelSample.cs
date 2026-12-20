using System.Numerics;
using OpenSquadron.Core.Formats.Hmt;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Tests.Formats.Hmt;

namespace OpenSquadron.Core.Tests.Export;

/// <summary>
/// Builds HOB objects in memory for the export tests; the materials are those of <see cref="HmtSample"/>:
/// 0 = "metal", textured with the 4 x 4 texture "hull", 1 = "plain", untextured.
/// </summary>
internal static class ModelSample
{
    public const int Textured = 0;
    public const int Plain = 1;

    public static HmtFile Materials() => HmtFile.Read(HmtSample.Build(), "sample_HMT");

    public static HobVertex Vertex(float x, float y, float z) =>
        new((short)(x * HobVertex.UnitScale), (short)(y * HobVertex.UnitScale), (short)(z * HobVertex.UnitScale), 0);

    public static HobColor Gray { get; } = new(128, 128, 128, 255);

    public static HobFace Face(HobFaceAttributes flags, int material, params HobCorner[] corners) => new()
    {
        Offset = 0,
        Flags = flags,
        MaterialIndex = material,
        Reserved08 = 0,
        Corners = corners,
    };

    public static HobCorner Corner(int vertex, int normal = 0, short u = 0, short v = 0, HobColor? color = null) =>
        new((ushort)vertex, (ushort)normal, color ?? Gray, u, v);

    /// <summary>
    /// A mesh with the corners of a unit square in the plane z = 0: (0,0), (1,0), (1,1), (0,1), and the normals
    /// -Z (length 1) and +Z (length 2).
    /// </summary>
    public static HobMesh Mesh(params HobFace[] faces) => new()
    {
        Offset = 0,
        EndOffset = 0,
        Flags = 0,
        Positions = [Vertex(0, 0, 0), Vertex(1, 0, 0), Vertex(1, 1, 0), Vertex(0, 1, 0)],
        Normals = [Vertex(0, 0, -1), Vertex(0, 0, 2)],
        Faces = faces,
    };

    public static HobNodeTransform Identity { get; } = new()
    {
        Flags = HobNodeAttributes.None,
        Translate = Vector3.Zero,
        Scale = Vector3.One,
        Rotation = Quaternion.Identity,
        AltTranslate = Vector3.Zero,
    };

    public static HobNode Node(
        int parent, IReadOnlyList<int> children, HobNodeTransform? transform, params HobMesh[] meshes) => new()
        {
            Offset = 0,
            ParentIndex = parent,
            Children = children,
            Transform = transform ?? Identity,
            Meshes = meshes,
            Unused14 = 0,
            Unused18 = 0,
        };

    /// <summary>
    /// An object; part <c>i</c> is node <c>i</c>, and the level 0 table lists the nodes' meshes.
    /// </summary>
    public static HobObject Object(
        IReadOnlyList<HobNode> nodes,
        HobLodTable?[]? lods = null,
        IReadOnlyList<HobPartName>? partNames = null,
        IReadOnlyList<HobAnchor>? anchors = null,
        string name = "ship")
    {
        HobLodTable?[] tables = lods ?? new HobLodTable?[4];
        tables[0] ??= new HobLodTable { MeshCount = 0, Groups = [.. nodes.Select(n => n.Meshes)] };
        return new HobObject
        {
            Name = name,
            Nodes = nodes,
            Parts = [.. nodes.Select((_, i) => new HobPart(0, i))],
            PartMeshCount = 0,
            LodTables = tables,
            MeshDirectory = [],
            PartNames = partNames ?? [],
            Anchors = anchors ?? [],
            Shapes = [],
            Alpha = 1,
            Reserved40 = 0,
            BoundingRadius = 0,
            BoundingRadiusSquared = 0,
            BoundingSphereCenter = Vector3.Zero,
            BoundingBoxMin = Vector3.Zero,
            BoundingBoxMax = Vector3.Zero,
        };
    }

    /// <summary>
    /// An object of one node with one mesh.
    /// </summary>
    public static HobObject Single(params HobFace[] faces) => Object([Node(-1, [], null, Mesh(faces))]);
}
