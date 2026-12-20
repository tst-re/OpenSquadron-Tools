namespace OpenSquadron.Core.Export;

/// <summary>
/// How a material's alpha is drawn.
/// </summary>
public enum ModelAlphaMode
{
    /// <summary>
    /// Alpha is ignored.
    /// </summary>
    Opaque,

    /// <summary>
    /// Pixels with alpha below one half are not drawn; for textures with transparent pixels.
    /// </summary>
    Mask,

    /// <summary>
    /// Blended with what is behind; for translucent faces.
    /// </summary>
    Blend,
}
