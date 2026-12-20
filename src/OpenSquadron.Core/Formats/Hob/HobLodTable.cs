namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// The meshes of one level of detail, per part. Engine: <c>struct hob_fg_header</c> and its slots in
/// <c>src/libs/roguepc/main/object/include/object/object_types.h</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#lod-tables">HOB format: LOD tables</seealso>
public sealed class HobLodTable
{
    /// <summary>
    /// Gets the stored <c>meshCount</c>, which the engine does not read.
    /// </summary>
    public required ushort MeshCount { get; init; }

    /// <summary>
    /// Gets the groups: group <c>i</c> lists the meshes of part <c>i</c> at this level. The meshes of level 0
    /// are the meshes of the scene nodes; those of levels 1 to 3 stand alone.
    /// </summary>
    public required IReadOnlyList<IReadOnlyList<HobMesh>> Groups { get; init; }
}
