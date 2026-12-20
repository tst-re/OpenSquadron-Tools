namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A scene node of an object: one part of the model, with its transform and the meshes drawn at level of
/// detail 0. Engine: <c>struct hob_node</c> in <c>src/libs/roguepc/main/object/include/object/object_types.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#scene-node">HOB format: scene node</seealso>
public sealed class HobNode
{
    /// <summary>
    /// Gets the file offset of the node.
    /// </summary>
    public required int Offset { get; init; }

    /// <summary>
    /// Gets the index of the parent in <see cref="HobObject.Nodes"/>; -1 for a node at the top of the tree.
    /// </summary>
    public required int ParentIndex { get; init; }

    /// <summary>
    /// Gets the indexes of the children in <see cref="HobObject.Nodes"/>, in sibling order.
    /// </summary>
    public required IReadOnlyList<int> Children { get; init; }

    /// <summary>
    /// Gets the transform relative to the parent.
    /// </summary>
    public required HobNodeTransform Transform { get; init; }

    /// <summary>
    /// Gets the meshes of the node's mesh chain.
    /// </summary>
    public required IReadOnlyList<HobMesh> Meshes { get; init; }

    /// <summary>
    /// Gets the stored <c>unused14</c> field; 0 in the game files.
    /// </summary>
    public required uint Unused14 { get; init; }

    /// <summary>
    /// Gets the stored <c>unused18</c> field; 0 in the game files.
    /// </summary>
    public required uint Unused18 { get; init; }
}
