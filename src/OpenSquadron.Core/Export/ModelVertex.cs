using System.Numerics;

namespace OpenSquadron.Core.Export;

/// <summary>
/// One vertex of a <see cref="ModelPrimitive"/>, in the space of its node.
/// </summary>
/// <param name="Position">The position, in model units.</param>
/// <param name="Normal">The unit normal.</param>
/// <param name="Color">The color: R, G, B, A packed little-endian (R in the low byte).</param>
/// <param name="Uv">The texture coordinates; V grows downwards, (0, 0) is the top left corner.</param>
public readonly record struct ModelVertex(Vector3 Position, Vector3 Normal, uint Color, Vector2 Uv)
{
    /// <summary>
    /// Packs a color into the layout of <see cref="Color"/>.
    /// </summary>
    /// <param name="r">Red.</param>
    /// <param name="g">Green.</param>
    /// <param name="b">Blue.</param>
    /// <param name="a">Alpha.</param>
    /// <returns>The packed color.</returns>
    public static uint PackColor(byte r, byte g, byte b, byte a) =>
        r | ((uint)g << 8) | ((uint)b << 16) | ((uint)a << 24);
}
