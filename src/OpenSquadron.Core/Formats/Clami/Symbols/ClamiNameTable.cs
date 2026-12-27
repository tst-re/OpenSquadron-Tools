namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// The names one scope declares.
/// </summary>
internal sealed class ClamiNameTable
{
    /// <summary>
    /// Gets the variables and parameters.
    /// </summary>
    public Dictionary<string, ClamiSymbolDraft> Variables { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the procedures.
    /// </summary>
    public Dictionary<string, ClamiSymbolDraft> Procedures { get; } = new(StringComparer.Ordinal);
}
