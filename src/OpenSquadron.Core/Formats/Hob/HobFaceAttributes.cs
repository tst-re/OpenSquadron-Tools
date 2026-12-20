namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// Bits of the <c>flags</c> field of a face. Engine: <c>HOB_FACE_FLAG_*</c> in
/// <c>src/libs/roguepc/main/object/include/object/hob.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#face">HOB format: face</seealso>
[Flags]
public enum HobFaceAttributes : uint
{
    /// <summary>
    /// No flag set.
    /// </summary>
    None = 0,

    /// <summary>
    /// Drawn in the depth-sorted translucent pass (<c>HOB_FACE_FLAG_TRANSLUCENT</c>).
    /// </summary>
    Translucent = 0x02,

    /// <summary>
    /// The face has UV pairs (<c>HOB_FACE_FLAG_UV</c>).
    /// </summary>
    Uv = 0x04,

    /// <summary>
    /// Four corners; clear = three (<c>HOB_FACE_FLAG_QUAD</c>).
    /// </summary>
    Quad = 0x08,

    /// <summary>
    /// One color per corner; clear = one color for the face (<c>HOB_FACE_FLAG_VERTEX_COLORS</c>).
    /// </summary>
    VertexColors = 0x10,

    /// <summary>
    /// One normal per corner; clear = one normal for the face (<c>HOB_FACE_FLAG_VERTEX_NORMALS</c>).
    /// </summary>
    VertexNormals = 0x20,

    /// <summary>
    /// Lit by the scene's lights through its normals; clear = the colors are drawn as stored
    /// (<c>HOB_FACE_FLAG_LIT</c>).
    /// </summary>
    Lit = 0x40,

    /// <summary>
    /// Not culled (<c>HOB_FACE_FLAG_TWO_SIDED</c>).
    /// </summary>
    TwoSided = 0x80,

    /// <summary>
    /// Not drawn (<c>HOB_FACE_FLAG_HIDDEN</c>).
    /// </summary>
    Hidden = 0x100,

    /// <summary>
    /// Not tested by the renderer (<c>HOB_FACE_FLAG_UNKNOWN_200</c>).
    /// </summary>
    Unknown200 = 0x200,

    /// <summary>
    /// Not tested by the renderer (<c>HOB_FACE_FLAG_UNKNOWN_400</c>).
    /// </summary>
    Unknown400 = 0x400,
}
