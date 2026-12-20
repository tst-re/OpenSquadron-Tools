namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// A material entry of an HMT file. Engine: <c>struct hmt_material_entry</c> in
/// <c>src/libs/roguepc/main/object/include/object/hmt.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md#material-entry">HMT format: material entry</seealso>
public sealed class HmtMaterial
{
    /// <summary>
    /// Gets the material name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the flags.
    /// </summary>
    public required HmtMaterialAttributes Flags { get; init; }

    /// <summary>
    /// Gets the index into <see cref="HmtFile.Textures"/> when <see cref="HmtMaterialAttributes.Textured"/> is set;
    /// null otherwise.
    /// </summary>
    public int? TextureIndex { get; init; }

    /// <summary>
    /// Gets the stored <c>texIdx</c> field, also when the material is not textured.
    /// </summary>
    public required ushort TextureIndexField { get; init; }

    /// <summary>
    /// Gets the factor on the ambient light.
    /// </summary>
    public required float Ambient { get; init; }

    /// <summary>
    /// Gets the factor on the diffuse light.
    /// </summary>
    public required float Diffuse { get; init; }

    /// <summary>
    /// Gets the specular factor; 0 skips the specular term.
    /// </summary>
    public required float Specular { get; init; }

    /// <summary>
    /// Gets the specular exponent.
    /// </summary>
    public required byte Shininess { get; init; }
}
