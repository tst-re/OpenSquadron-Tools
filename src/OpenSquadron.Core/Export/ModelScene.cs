namespace OpenSquadron.Core.Export;

/// <summary>
/// One model ready to be written to a 3D file format: a tree of nodes with triangles, materials and textures.
/// The coordinates are those of glTF: right-handed, +Y up, the model's front towards +Z.
/// </summary>
public sealed class ModelScene
{
    /// <summary>
    /// Gets the model name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the nodes: the root first, every parent before its children.
    /// </summary>
    public required IReadOnlyList<ModelNode> Nodes { get; init; }

    /// <summary>
    /// Gets the materials.
    /// </summary>
    public required IReadOnlyList<ModelMaterial> Materials { get; init; }

    /// <summary>
    /// Gets the textures the materials use.
    /// </summary>
    public required IReadOnlyList<ModelTexture> Textures { get; init; }
}
