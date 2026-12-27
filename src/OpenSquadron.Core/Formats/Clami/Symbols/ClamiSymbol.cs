namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// A name with one meaning, and every place that uses it.
/// </summary>
/// <param name="Kind">What the name stands for.</param>
/// <param name="Scope">Where it is known, for a name that a script declares.</param>
/// <param name="Name">The name.</param>
/// <param name="Usages">The places, declarations included, by file, line and column.</param>
public sealed record ClamiSymbol(
    ClamiSymbolKind Kind, ClamiScope Scope, string Name, IReadOnlyList<ClamiUsage> Usages);
