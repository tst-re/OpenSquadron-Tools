namespace OpenSquadron.Core.Export;

/// <summary>
/// The materials and textures of the scene that <see cref="ModelSceneBuilder"/> is building, with the lookups that
/// share them between faces.
/// </summary>
internal sealed class ModelSceneState
{
    /// <summary>
    /// Gets the materials of the scene.
    /// </summary>
    public List<ModelMaterial> Materials { get; } = [];

    /// <summary>
    /// Gets the textures of the scene.
    /// </summary>
    public List<ModelTexture> Textures { get; } = [];

    /// <summary>
    /// Gets the index in <see cref="Materials"/> of an HMT material with the face flags that change its drawing.
    /// </summary>
    public Dictionary<(int Material, bool Unlit, bool Translucent, bool TwoSided), int> MaterialIndex { get; } = [];

    /// <summary>
    /// Gets the index in <see cref="Textures"/> of an HMT texture index.
    /// </summary>
    public Dictionary<int, int> TextureIndex { get; } = [];
}
