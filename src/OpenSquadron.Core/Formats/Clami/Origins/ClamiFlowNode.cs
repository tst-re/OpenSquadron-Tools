using OpenSquadron.Core.Formats.Clami.Symbols;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// A symbol in one view.
/// </summary>
/// <param name="Symbol">The symbol.</param>
/// <param name="View">The name of the view; empty for a <c>public</c> name, which all views share.</param>
internal readonly record struct ClamiFlowNode(ClamiSymbol Symbol, string View)
{
    /// <summary>
    /// Compares the symbol by identity; its list of usages is long.
    /// </summary>
    /// <param name="other">The other node.</param>
    /// <returns>Whether both are the same symbol in the same view.</returns>
    public bool Equals(ClamiFlowNode other) => ReferenceEquals(Symbol, other.Symbol) && View == other.View;

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Symbol), View);
}
