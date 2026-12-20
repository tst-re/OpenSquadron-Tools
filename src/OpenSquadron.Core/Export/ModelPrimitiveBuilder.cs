namespace OpenSquadron.Core.Export;

/// <summary>
/// Collects the triangles of one <see cref="ModelPrimitive"/>, storing equal vertices once.
/// </summary>
internal sealed class ModelPrimitiveBuilder
{
    private readonly List<ModelVertex> vertices = [];
    private readonly Dictionary<ModelVertex, int> lookup = [];

    /// <summary>
    /// Gets the triangle indices added so far.
    /// </summary>
    public List<int> Indices { get; } = [];

    /// <summary>
    /// Adds a vertex, or finds an equal one added before.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The index of the vertex.</returns>
    public int Add(ModelVertex vertex)
    {
        if (!lookup.TryGetValue(vertex, out int index))
        {
            index = vertices.Count;
            vertices.Add(vertex);
            lookup.Add(vertex, index);
        }

        return index;
    }

    /// <summary>
    /// Creates the primitive.
    /// </summary>
    /// <param name="material">The index of its material in <see cref="ModelScene.Materials"/>.</param>
    /// <returns>The primitive, sharing this builder's lists.</returns>
    public ModelPrimitive ToPrimitive(int material) => new()
    {
        Material = material,
        Vertices = vertices,
        Indices = Indices,
    };
}
