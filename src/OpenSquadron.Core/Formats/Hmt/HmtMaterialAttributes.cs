namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// Bits of the <c>flags</c> field of a material entry. Engine: <c>HMT_MAT_FLAG_*</c> in
/// <c>src/libs/roguepc/main/object/include/object/hmt.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md#material-entry">HMT format: material entry</seealso>
[Flags]
public enum HmtMaterialAttributes : ushort
{
    /// <summary>
    /// No flag set.
    /// </summary>
    None = 0,

    /// <summary>
    /// The material samples the texture <see cref="HmtMaterial.TextureIndex"/> (<c>HMT_MAT_FLAG_TEXTURED</c>).
    /// </summary>
    Textured = 0x0001,

    /// <summary>
    /// The renderer's own type bit; the loader does not test it (<c>HMT_MAT_FLAG_UNKNOWN_02</c>).
    /// </summary>
    Unknown02 = 0x0002,
}
