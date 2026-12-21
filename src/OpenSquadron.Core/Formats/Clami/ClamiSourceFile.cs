using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// A file that code of a <see cref="ClamiText"/> comes from: the SLB or script file, or a file it includes.
/// </summary>
/// <param name="DisplayPath">The path in messages.</param>
/// <param name="Name">The entry name, for finding include cycles; null when the file has none.</param>
/// <param name="Parent">The index of the including file; -1 for the first file.</param>
/// <param name="IncludedAt">The <c>#include</c> directive that inserted the file; null for the first file.</param>
internal sealed record ClamiSourceFile(string DisplayPath, string? Name, int Parent, SlbLocation? IncludedAt);
