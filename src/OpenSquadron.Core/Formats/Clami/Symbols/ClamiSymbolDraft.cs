using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// A symbol of one view while its usages are collected.
/// </summary>
internal sealed class ClamiSymbolDraft(ClamiSymbolKind kind, ClamiScope scope, string name)
{
    /// <summary>
    /// Gets what the name stands for.
    /// </summary>
    public ClamiSymbolKind Kind { get; } = kind;

    /// <summary>
    /// Gets where the name is known.
    /// </summary>
    public ClamiScope Scope { get; } = scope;

    /// <summary>
    /// Gets the name.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// Gets or sets a value indicating whether a declaration gives the variable a size.
    /// </summary>
    public bool IsArray { get; set; }

    /// <summary>
    /// Gets the places found so far, with the name of the view.
    /// </summary>
    public List<(ClamiUsageKind Kind, SlbLocation Location, string Text, string View)> Usages { get; } = [];

    /// <summary>
    /// Gets the names in the scripts that stand for the symbol: the script, the offset of the name and the view.
    /// </summary>
    public List<(ClamiSyntaxTree Tree, int Start, string View)> Names { get; } = [];
}
