using System.Numerics;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// One model of a HOB file: its scene tree of parts, levels of detail, named meshes and parts, anchors and
/// collision shapes. Engine: <c>struct hob_object</c> in
/// <c>src/libs/roguepc/main/object/include/object/object_types.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#object-record">HOB format: object record</seealso>
public sealed class HobObject
{
    /// <summary>
    /// Gets the model name, the name the game looks up.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the scene nodes in depth-first order, the root first; empty when the object has no scene root. In
    /// the game files node <c>i</c> is part <c>i</c>.
    /// </summary>
    public required IReadOnlyList<HobNode> Nodes { get; init; }

    /// <summary>
    /// Gets the part table; empty when the object has none.
    /// </summary>
    public required IReadOnlyList<HobPart> Parts { get; init; }

    /// <summary>
    /// Gets the stored <c>extraCount</c> of the part table: the number of meshes of all parts at level 0; 0
    /// without a part table.
    /// </summary>
    public required ushort PartMeshCount { get; init; }

    /// <summary>
    /// Gets the LOD tables of levels 0 to 3; an entry is null when the level is missing.
    /// </summary>
    public required IReadOnlyList<HobLodTable?> LodTables { get; init; }

    /// <summary>
    /// Gets the mesh directory.
    /// </summary>
    public required IReadOnlyList<HobMeshName> MeshDirectory { get; init; }

    /// <summary>
    /// Gets the part names.
    /// </summary>
    public required IReadOnlyList<HobPartName> PartNames { get; init; }

    /// <summary>
    /// Gets the anchors.
    /// </summary>
    public required IReadOnlyList<HobAnchor> Anchors { get; init; }

    /// <summary>
    /// Gets the collision shapes.
    /// </summary>
    public required IReadOnlyList<HobShape> Shapes { get; init; }

    /// <summary>
    /// Gets the value <c>object_GetAlpha_471D73</c> returns.
    /// </summary>
    public required float Alpha { get; init; }

    /// <summary>
    /// Gets the stored <c>reserved40</c> field; 0 in the game files.
    /// </summary>
    public required uint Reserved40 { get; init; }

    /// <summary>
    /// Gets the radius of the model, used to cull front-end models.
    /// </summary>
    public required float BoundingRadius { get; init; }

    /// <summary>
    /// Gets the radius value of the collision sphere (<c>boundingRadiusSquared</c>; not the square of
    /// <see cref="BoundingRadius"/> in the game files).
    /// </summary>
    public required float BoundingRadiusSquared { get; init; }

    /// <summary>
    /// Gets the center of the bounding sphere in model space.
    /// </summary>
    public required Vector3 BoundingSphereCenter { get; init; }

    /// <summary>
    /// Gets the minimum corner of the bounding box.
    /// </summary>
    public required Vector3 BoundingBoxMin { get; init; }

    /// <summary>
    /// Gets the maximum corner of the bounding box.
    /// </summary>
    public required Vector3 BoundingBoxMax { get; init; }
}
