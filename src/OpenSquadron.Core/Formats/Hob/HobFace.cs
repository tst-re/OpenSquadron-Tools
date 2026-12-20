namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A triangle or quad of a mesh. Engine: <c>struct hob_face_header</c> and the blocks its <c>layoutWord</c>
/// locates, in <c>src/libs/roguepc/main/object/include/object/object_types.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#face">HOB format: face</seealso>
public sealed class HobFace
{
    /// <summary>
    /// Gets the file offset of the face.
    /// </summary>
    public required int Offset { get; init; }

    /// <summary>
    /// Gets the flags.
    /// </summary>
    public required HobFaceAttributes Flags { get; init; }

    /// <summary>
    /// Gets the index of the material in the model's HMT file.
    /// </summary>
    public required int MaterialIndex { get; init; }

    /// <summary>
    /// Gets the stored <c>reserved08</c> field; 0 in the game files.
    /// </summary>
    public required ushort Reserved08 { get; init; }

    /// <summary>
    /// Gets the corners: four for a quad, drawn as the triangles (0, 1, 2) and (0, 2, 3), else three.
    /// </summary>
    public required IReadOnlyList<HobCorner> Corners { get; init; }
}
