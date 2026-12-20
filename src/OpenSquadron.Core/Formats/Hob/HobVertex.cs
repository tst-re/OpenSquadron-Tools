using System.Numerics;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// An entry of a mesh's position or normal array: three fixed-point coordinates with 8 fraction bits. Engine:
/// <c>struct hob_vertex</c> in <c>src/libs/roguepc/main/object/include/object/hob.h</c>.
/// </summary>
/// <param name="X">X, in 1/256 model units.</param>
/// <param name="Y">Y, in 1/256 model units; +Y points down.</param>
/// <param name="Z">Z, in 1/256 model units; +Z points forward.</param>
/// <param name="Tail">The fourth value; 0 in the game files.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#positions-and-normals">HOB format: positions and normals</seealso>
public readonly record struct HobVertex(short X, short Y, short Z, short Tail)
{
    /// <summary>
    /// The value of one model unit: positions and normals are stored as <c>value / 256</c>.
    /// </summary>
    public const float UnitScale = 256f;

    /// <summary>
    /// Gets the coordinates in model units.
    /// </summary>
    /// <returns>(X, Y, Z) / 256.</returns>
    public Vector3 ToVector3() => new Vector3(X, Y, Z) / UnitScale;
}
