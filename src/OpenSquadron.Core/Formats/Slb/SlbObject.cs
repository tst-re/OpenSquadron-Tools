namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// An object record of an SLB file: the fields of <c>struct sobj_instance_base</c>
/// (<c>src/libs/fett/swe/include/swe/sobj.h</c>), the object's script and the data of its type.
/// </summary>
/// <remarks>
/// Fields are named as in the format document, for example <c>rect.x</c>, <c>stateFlags</c>, <c>slaveName</c> or,
/// for a graphic, <c>cropLeft</c> and <c>imagePath</c>. A number that is missing from its line is not in
/// <see cref="Numbers"/>: the object keeps its default for it. A <c>%lx</c> value is stored as its 32-bit pattern.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#object-record"/>
public sealed class SlbObject
{
    /// <summary>
    /// Gets the object's name, trimmed.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the type tag as written, for example <c>GRPH</c>.
    /// </summary>
    public required string TypeTag { get; init; }

    /// <summary>
    /// Gets the type index as written; null when the line has none.
    /// </summary>
    public int? TypeIndex { get; init; }

    /// <summary>
    /// Gets the type the reader finds for the tag.
    /// </summary>
    public required SlbObjectType Type { get; init; }

    /// <summary>
    /// Gets the numeric fields that the file sets, by name.
    /// </summary>
    public required IReadOnlyDictionary<string, long> Numbers { get; init; }

    /// <summary>
    /// Gets the trimmed text fields, by name; an empty line gives an empty value.
    /// </summary>
    public required IReadOnlyDictionary<string, string> Texts { get; init; }

    /// <summary>
    /// Gets the object's script block.
    /// </summary>
    public required SlbScriptBlock Script { get; init; }

    /// <summary>
    /// Gets the text block of a TEXT or RADO object, line ends included; null for the other types.
    /// </summary>
    public byte[]? TextBlock { get; init; }

    /// <summary>
    /// Gets the object's first line.
    /// </summary>
    public required SlbLocation Location { get; init; }
}
