namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// An entry of an object's part table. Engine: <c>struct hob_part_def</c> in
/// <c>src/libs/roguepc/main/object/include/object/object_types.h</c>.
/// </summary>
/// <param name="GraphLinkBits">
/// The stored <c>graphLinkBits</c>: four 6-bit part numbers, 1-based, 0 = none.
/// </param>
/// <param name="NodeIndex">Index of the part's scene node in <see cref="HobObject.Nodes"/>.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#part-table">HOB format: part table</seealso>
public readonly record struct HobPart(uint GraphLinkBits, int NodeIndex)
{
    /// <summary>
    /// Gets the 1-based part number of the next sibling (bits 24..29); 0 = none.
    /// </summary>
    public int Next => (int)((GraphLinkBits >> 24) & 0x3F);

    /// <summary>
    /// Gets the 1-based part number of the previous sibling (bits 18..23); 0 = none.
    /// </summary>
    public int Previous => (int)((GraphLinkBits >> 18) & 0x3F);

    /// <summary>
    /// Gets the 1-based part number of the parent (bits 12..17); 0 = none.
    /// </summary>
    public int Parent => (int)((GraphLinkBits >> 12) & 0x3F);

    /// <summary>
    /// Gets the 1-based part number of the first child (bits 6..11); 0 = none.
    /// </summary>
    public int FirstChild => (int)((GraphLinkBits >> 6) & 0x3F);
}
