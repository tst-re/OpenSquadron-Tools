namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// One line of an object record, as the engine's reader of the type reads it.
/// </summary>
/// <param name="Kind">What the reader does with the line.</param>
/// <param name="Limit">The buffer size the line is read with.</param>
/// <param name="Fields">The field names: one per number, one for a trimmed value or a text block, the count and the
/// name prefix for <see cref="SlbLineKind.Children"/>.</param>
/// <param name="Hex">For <see cref="SlbLineKind.Numbers"/>: per number, true for <c>%lx</c>.</param>
/// <param name="MaxLength">For a trimmed value: the longest value its field holds, 0 for no limit; for
/// <see cref="SlbLineKind.Children"/>: the most names the table holds.</param>
/// <param name="Word">For a skipped line: the word the <c>Save</c> function writes, or null.</param>
internal sealed record SlbLineSpec(
    SlbLineKind Kind, int Limit, string[] Fields, bool[] Hex, int MaxLength = 0, string? Word = null)
{
    /// <summary>
    /// A skipped line.
    /// </summary>
    public static SlbLineSpec Skip(int limit, string? word = null) => new(SlbLineKind.Skip, limit, [], [], 0, word);

    /// <summary>
    /// A line of numbers, each given as <c>d name</c>, <c>ld name</c> or <c>lx name</c>.
    /// </summary>
    public static SlbLineSpec Numbers(int limit, params string[] conversions) => new(
        SlbLineKind.Numbers,
        limit,
        [.. conversions.Select(c => c.Split(' ')[1])],
        [.. conversions.Select(c => c.StartsWith("lx ", StringComparison.Ordinal))]);

    /// <summary>
    /// A trimmed text value.
    /// </summary>
    public static SlbLineSpec Trimmed(int limit, string field, int maxLength = 0) =>
        new(SlbLineKind.Trimmed, limit, [field], [], maxLength);

    /// <summary>
    /// A text block up to <c>TEND</c>.
    /// </summary>
    public static SlbLineSpec TextBlock(string field) => new(SlbLineKind.TextBlock, 4999, [field], []);

    /// <summary>
    /// A count and that many trimmed names.
    /// </summary>
    public static SlbLineSpec Children(string countField, string nameField, int maxCount) =>
        new(SlbLineKind.Children, 79, [countField, nameField], [], maxCount);
}
