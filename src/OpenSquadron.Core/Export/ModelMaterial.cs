namespace OpenSquadron.Core.Export;

/// <summary>
/// A material of an exported model: an HMT material together with the face flags that change how it is drawn.
/// The base color is white; the colors of the vertices tint it.
/// </summary>
public sealed class ModelMaterial
{
    /// <summary>
    /// Gets the name: the HMT material name, with suffixes for the face flags.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the index of the texture in <see cref="ModelScene.Textures"/>; null for an untextured material.
    /// </summary>
    public int? Texture { get; init; }

    /// <summary>
    /// Gets a value indicating whether the faces are drawn without lighting, in their stored colors.
    /// </summary>
    public required bool Unlit { get; init; }

    /// <summary>
    /// Gets how alpha is drawn.
    /// </summary>
    public required ModelAlphaMode AlphaMode { get; init; }

    /// <summary>
    /// Gets a value indicating whether both sides of the faces are drawn.
    /// </summary>
    public required bool DoubleSided { get; init; }
}
