using System.Numerics;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// One frame of an anchor, in part space. Engine: <c>struct object_anchor_item</c> in
/// <c>src/libs/roguepc/main/object/include/object/object_types.h</c>.
/// </summary>
/// <param name="Position">The origin.</param>
/// <param name="Axis1">The first axis; the third axis is the cross product of the two.</param>
/// <param name="Axis2">The second axis.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#anchors">HOB format: anchors</seealso>
public readonly record struct HobAnchorItem(Vector3 Position, Vector3 Axis1, Vector3 Axis2);
