namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// A token of CLAMI code.
/// </summary>
/// <param name="Kind">The kind of token.</param>
/// <param name="Start">The offset of its first byte in the code.</param>
/// <param name="Length">Its length in bytes, quotes and comment marks included.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#tokens"/>
public readonly record struct ClamiToken(ClamiTokenKind Kind, int Start, int Length);
