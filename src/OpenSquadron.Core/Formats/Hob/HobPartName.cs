namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// An entry of an object's part names: a part that game code looks up by name.
/// </summary>
/// <param name="Name">The name, at most 9 characters.</param>
/// <param name="PartIndex">The 0-based part number, below the part count.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#part-names">HOB format: part names</seealso>
public sealed record HobPartName(string Name, int PartIndex);
