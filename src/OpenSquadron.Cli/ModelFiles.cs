namespace OpenSquadron.Cli;

/// <summary>
/// A model of <see cref="ModelSource"/>: a HOB file and its HMT file.
/// </summary>
/// <param name="Path">The path without the suffix, with <c>/</c> between the parts, for example
/// <c>data/crafts/ship</c>.</param>
/// <param name="ReadHob">Reads the HOB file.</param>
/// <param name="ReadHmt">Reads the HMT file.</param>
internal sealed record ModelFiles(string Path, Func<byte[]> ReadHob, Func<byte[]> ReadHmt);
