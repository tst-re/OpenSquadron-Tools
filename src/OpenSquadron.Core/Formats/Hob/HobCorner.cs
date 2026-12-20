namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// One corner of a face, with the values that apply to it. A face with one color or one normal gives the same
/// value to every corner.
/// </summary>
/// <param name="VertexIndex">Index into <see cref="HobMesh.Positions"/>.</param>
/// <param name="NormalIndex">
/// Index into <see cref="HobMesh.Normals"/>, below the normal count only in lit faces
/// (<see cref="HobFaceAttributes.Lit"/>). A face has one normal per corner only when it also is lit or has a
/// color per corner; otherwise every corner gets the face's first stored value, as the renderer reads it.
/// </param>
/// <param name="Color">The color.</param>
/// <param name="U">U, fixed point with 12 fraction bits (<c>value / 4096</c>); 0 without UV pairs.</param>
/// <param name="V">V, fixed point with 12 fraction bits, growing downwards; 0 without UV pairs.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#face">HOB format: face</seealso>
public readonly record struct HobCorner(ushort VertexIndex, ushort NormalIndex, HobColor Color, short U, short V)
{
    /// <summary>
    /// The value of 1.0 in a UV coordinate: UV pairs are stored as <c>value / 4096</c>.
    /// </summary>
    public const float UvScale = 4096f;
}
