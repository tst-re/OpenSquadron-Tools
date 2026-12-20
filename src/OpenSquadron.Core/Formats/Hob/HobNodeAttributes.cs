namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// Transform bits of a scene node, its <c>flags</c> field. Engine: <c>HOB_NODE_FLAG_*</c> in
/// <c>src/libs/roguepc/main/object/include/object/hob.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#node-transform">HOB format: node transform</seealso>
[Flags]
public enum HobNodeAttributes : uint
{
    /// <summary>
    /// No flag set: the node's transform is the identity.
    /// </summary>
    None = 0,

    /// <summary>
    /// The pivot <see cref="HobNodeTransform.Translate"/> is subtracted first (<c>HOB_NODE_FLAG_TRANSLATE</c>).
    /// </summary>
    Translate = 0x01,

    /// <summary>
    /// Scaled by <see cref="HobNodeTransform.Scale"/> (<c>HOB_NODE_FLAG_SCALE</c>).
    /// </summary>
    Scale = 0x02,

    /// <summary>
    /// Rotated by <see cref="HobNodeTransform.Rotation"/> (<c>HOB_NODE_FLAG_ROTATE_QUAT</c>).
    /// </summary>
    RotateQuaternion = 0x04,

    /// <summary>
    /// The offset added last is <see cref="HobNodeTransform.AltTranslate"/>, plus the pivot with
    /// <see cref="Translate"/> (<c>HOB_NODE_FLAG_DOUBLE_TRANSLATE</c>).
    /// </summary>
    DoubleTranslate = 0x08,
}
