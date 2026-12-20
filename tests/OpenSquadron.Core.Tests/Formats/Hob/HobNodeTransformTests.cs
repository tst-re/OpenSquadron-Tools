using System.Numerics;
using OpenSquadron.Core.Formats.Hob;

namespace OpenSquadron.Core.Tests.Formats.Hob;

/// <summary>
/// The node transform <c>R * S * (p - t) + o</c> as the format document defines it.
/// </summary>
public class HobNodeTransformTests
{
    private static readonly Vector3 TranslateValue = new(1, 2, 3);
    private static readonly Vector3 AltValue = new(10, 20, 30);

    private static HobNodeTransform Transform(HobNodeAttributes flags, Quaternion rotation) => new()
    {
        Flags = flags,
        Translate = TranslateValue,
        Scale = new Vector3(2, 3, 4),
        Rotation = rotation,
        AltTranslate = AltValue,
    };

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < 1e-4f, $"Expected {expected}, got {actual}.");

    [Fact]
    public void Without_flags_the_transform_is_the_identity()
    {
        HobNodeTransform t = Transform(HobNodeAttributes.None, new Quaternion(1, 2, 3, 4));

        Near(new Vector3(5, 6, 7), t.Apply(new Vector3(5, 6, 7)));
    }

    [Fact]
    public void Translate_alone_maps_the_pivot_to_itself()
    {
        HobNodeTransform t = Transform(HobNodeAttributes.Translate | HobNodeAttributes.Scale, Quaternion.Identity);

        // (p - t) scaled, then + t.
        Near(new Vector3(1 + (2 * 4), 2 + (3 * 4), 3 + (4 * 4)), t.Apply(new Vector3(5, 6, 7)));
    }

    [Theory]
    [InlineData(HobNodeAttributes.DoubleTranslate, 10, 20, 30)]
    [InlineData(HobNodeAttributes.DoubleTranslate | HobNodeAttributes.Translate, 11, 22, 33)]
    public void Double_translate_sets_the_offset(HobNodeAttributes flags, float x, float y, float z)
    {
        HobNodeTransform t = Transform(flags, Quaternion.Identity);
        Vector3 pivot = (flags & HobNodeAttributes.Translate) != 0 ? TranslateValue : Vector3.Zero;

        Near(new Vector3(x, y, z), t.Apply(pivot));
    }

    [Fact]
    public void Rotation_uses_the_quaternion_without_normalizing_it_first()
    {
        // W, X, Y, Z = (1, 0, 0, 1) * 3: 90 degrees about +Z for column vectors, so +X goes to +Y.
        HobNodeTransform t = Transform(HobNodeAttributes.RotateQuaternion, new Quaternion(0, 0, 3, 3));

        Near(new Vector3(0, 1, 0), t.Apply(Vector3.UnitX));
        Near(new Vector3(-1, 0, 0), t.Apply(Vector3.UnitY));
    }

    [Fact]
    public void Matrix_applies_pivot_scale_rotation_and_offset_in_order()
    {
        HobNodeAttributes all = HobNodeAttributes.Translate | HobNodeAttributes.Scale |
                                HobNodeAttributes.RotateQuaternion | HobNodeAttributes.DoubleTranslate;
        HobNodeTransform t = Transform(all, new Quaternion(0, 0, 1, 1));
        var p = new Vector3(2, 3, 5);

        // p - t = (1, 1, 2); scaled (2, 3, 8); rotated (-3, 2, 8); + (11, 22, 33).
        Near(new Vector3(8, 24, 41), t.Apply(p));
    }

    [Fact]
    public void Zero_quaternion_does_not_rotate()
    {
        HobNodeTransform t = Transform(HobNodeAttributes.RotateQuaternion, default);

        Near(Vector3.UnitX, t.Apply(Vector3.UnitX));
    }
}
