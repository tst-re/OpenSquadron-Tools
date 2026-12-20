namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A mesh: a position array, a normal array and the faces of its face chain. Engine: <c>struct hob_meshdef0</c>
/// in <c>src/libs/roguepc/main/object/include/object/object_types.h</c>, the file image of the renderer's
/// <c>hal_object</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#mesh">HOB format: mesh</seealso>
public sealed class HobMesh
{
    /// <summary>
    /// Gets the file offset of the mesh record (after its end word).
    /// </summary>
    public required int Offset { get; init; }

    /// <summary>
    /// Gets the file offset just past the mesh's last face (the end word before the record).
    /// </summary>
    public required int EndOffset { get; init; }

    /// <summary>
    /// Gets the stored <c>flags</c> field; 0 in the game files.
    /// </summary>
    public required uint Flags { get; init; }

    /// <summary>
    /// Gets the positions.
    /// </summary>
    public required IReadOnlyList<HobVertex> Positions { get; init; }

    /// <summary>
    /// Gets the normals; a normal of length 256 is 1.0.
    /// </summary>
    public required IReadOnlyList<HobVertex> Normals { get; init; }

    /// <summary>
    /// Gets the faces of all nodes of the face chain, in chain order.
    /// </summary>
    public required IReadOnlyList<HobFace> Faces { get; init; }
}
