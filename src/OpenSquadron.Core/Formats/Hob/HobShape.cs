using System.Numerics;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A collision shape tested by rays. Engine: <c>struct raytest_shape_entry</c> in
/// <c>src/libs/roguepc/main/raytest/include/raytest/raytest.h</c>.
/// </summary>
/// <param name="ShapeType">0 = box, 1 = cylinder along Y; the ray test stops at any other value.</param>
/// <param name="PartIndex">The 0-based part number, below the part count.</param>
/// <param name="Min">The minimum corner, in part space.</param>
/// <param name="Max">The maximum corner, in part space.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#collision-shapes">HOB format: collision shapes</seealso>
public readonly record struct HobShape(byte ShapeType, int PartIndex, Vector3 Min, Vector3 Max);
