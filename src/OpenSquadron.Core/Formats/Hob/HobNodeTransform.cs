using System.Numerics;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// The transform fields of a scene node, from which the loader builds the node's matrix
/// (<c>object_SetupLod0Mesh_4727A4</c>): a point <c>p</c> maps to <c>R * S * (p - t) + o</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#node-transform">HOB format: node transform</seealso>
public sealed class HobNodeTransform
{
    /// <summary>
    /// Gets the flags that select the parts of the transform.
    /// </summary>
    public required HobNodeAttributes Flags { get; init; }

    /// <summary>
    /// Gets the pivot (<c>translate</c>).
    /// </summary>
    public required Vector3 Translate { get; init; }

    /// <summary>
    /// Gets the scale.
    /// </summary>
    public required Vector3 Scale { get; init; }

    /// <summary>
    /// Gets the rotation quaternion as stored (in the file: W, X, Y, Z); it need not be normalized.
    /// </summary>
    public required Quaternion Rotation { get; init; }

    /// <summary>
    /// Gets the offset (<c>altTranslate</c>).
    /// </summary>
    public required Vector3 AltTranslate { get; init; }

    /// <summary>
    /// Gets the pivot <c>t</c> subtracted first.
    /// </summary>
    public Vector3 Pivot => (Flags & HobNodeAttributes.Translate) != 0 ? Translate : Vector3.Zero;

    /// <summary>
    /// Gets the offset <c>o</c> added last.
    /// </summary>
    public Vector3 Offset => (Flags & HobNodeAttributes.DoubleTranslate) != 0
        ? AltTranslate + Pivot
        : Pivot;

    /// <summary>
    /// Gets the rotation the engine applies: the stored quaternion scaled by <c>2 / |q|²</c>, as a rotation
    /// matrix for column vectors (<c>R</c> in <c>R * S * (p - t) + o</c>); the identity without
    /// <see cref="HobNodeAttributes.RotateQuaternion"/> or for a zero quaternion.
    /// </summary>
    /// <returns>A 3 x 3 matrix, row by row.</returns>
    public float[,] RotationMatrix()
    {
        float x = Rotation.X;
        float y = Rotation.Y;
        float z = Rotation.Z;
        float w = Rotation.W;
        float norm = (x * x) + (y * y) + (z * z) + (w * w);
        if ((Flags & HobNodeAttributes.RotateQuaternion) == 0 || norm == 0f)
        {
            return new float[,] { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
        }

        float s = 2f / norm;
        return new float[,]
        {
            { 1 - (s * ((y * y) + (z * z))), s * ((x * y) - (w * z)), s * ((x * z) + (w * y)) },
            { s * ((x * y) + (w * z)), 1 - (s * ((x * x) + (z * z))), s * ((y * z) - (w * x)) },
            { s * ((x * z) - (w * y)), s * ((y * z) + (w * x)), 1 - (s * ((x * x) + (y * y))) },
        };
    }

    /// <summary>
    /// Gets the node's matrix in the convention of <see cref="System.Numerics"/>: a point transforms as
    /// <c>Vector3.Transform(p, matrix)</c>, so a part's matrix relative to the model is
    /// <c>node * parent * ... * root</c>.
    /// </summary>
    /// <returns>The matrix of <c>R * S * (p - t) + o</c>.</returns>
    public Matrix4x4 ToMatrix()
    {
        float[,] r = RotationMatrix();
        Vector3 s = (Flags & HobNodeAttributes.Scale) != 0 ? Scale : Vector3.One;

        // Row-vector form: the transpose of R * S.
        var linear = new Matrix4x4(
            r[0, 0] * s.X, r[1, 0] * s.X, r[2, 0] * s.X, 0,
            r[0, 1] * s.Y, r[1, 1] * s.Y, r[2, 1] * s.Y, 0,
            r[0, 2] * s.Z, r[1, 2] * s.Z, r[2, 2] * s.Z, 0,
            0, 0, 0, 1);
        return Matrix4x4.CreateTranslation(-Pivot) * linear * Matrix4x4.CreateTranslation(Offset);
    }

    /// <summary>
    /// Transforms a point of the node into its parent's space.
    /// </summary>
    /// <param name="point">The point, in model units.</param>
    /// <returns><c>R * S * (point - t) + o</c>.</returns>
    public Vector3 Apply(Vector3 point) => Vector3.Transform(point, ToMatrix());
}
