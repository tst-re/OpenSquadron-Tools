using System.Numerics;

namespace OpenSquadron.Core.Export;

/// <summary>
/// A node of an exported model: a transform relative to the parent, and the triangles drawn in its space.
/// A point maps to the parent's space as <c>translation + rotation * (scale * p)</c>.
/// </summary>
public sealed class ModelNode
{
    /// <summary>
    /// Gets the name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the index of the parent in <see cref="ModelScene.Nodes"/>; -1 for the root.
    /// </summary>
    public required int Parent { get; init; }

    /// <summary>
    /// Gets the translation.
    /// </summary>
    public Vector3 Translation { get; init; }

    /// <summary>
    /// Gets the rotation, a unit quaternion.
    /// </summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;

    /// <summary>
    /// Gets the scale.
    /// </summary>
    public Vector3 Scale { get; init; } = Vector3.One;

    /// <summary>
    /// Gets the triangles, one primitive per material; empty for a node without geometry.
    /// </summary>
    public IReadOnlyList<ModelPrimitive> Primitives { get; init; } = [];

    /// <summary>
    /// Gets the transform as a matrix in the convention of <see cref="System.Numerics"/>: a point transforms as
    /// <c>Vector3.Transform(p, matrix)</c>.
    /// </summary>
    /// <returns>The matrix of scale, then rotation, then translation.</returns>
    public Matrix4x4 ToMatrix() =>
        Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Rotation) *
        Matrix4x4.CreateTranslation(Translation);
}
