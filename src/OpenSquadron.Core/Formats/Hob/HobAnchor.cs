namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A named set of frames on a part, such as a weapon hard point.
/// </summary>
/// <param name="Name">The name, at most 6 characters.</param>
/// <param name="PartIndex">The 0-based part number, below the part count.</param>
/// <param name="Items">The frames.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#anchors">HOB format: anchors</seealso>
public sealed record HobAnchor(string Name, int PartIndex, IReadOnlyList<HobAnchorItem> Items);
