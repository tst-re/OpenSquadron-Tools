namespace OpenSquadron.Core.Export;

/// <summary>
/// Triangles of one node that share a material.
/// </summary>
public sealed class ModelPrimitive
{
    /// <summary>
    /// Gets the index of the material in <see cref="ModelScene.Materials"/>.
    /// </summary>
    public required int Material { get; init; }

    /// <summary>
    /// Gets the vertices.
    /// </summary>
    public required IReadOnlyList<ModelVertex> Vertices { get; init; }

    /// <summary>
    /// Gets the triangles: three indexes into <see cref="Vertices"/> each, counter-clockwise seen from the front.
    /// </summary>
    public required IReadOnlyList<int> Indices { get; init; }
}
