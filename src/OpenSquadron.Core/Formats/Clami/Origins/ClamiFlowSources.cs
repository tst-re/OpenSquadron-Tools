using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// The places that give a symbol its values.
/// </summary>
internal sealed class ClamiFlowSources
{
    /// <summary>
    /// Gets the values assigned to the variable or to an element of the array; for a procedure its results.
    /// </summary>
    public List<(ClamiExpression Value, ClamiFlowPlace Place)> Values { get; } = [];

    /// <summary>
    /// Gets the values written to the memory that the variable points to (<c>p[i] = value</c>).
    /// </summary>
    public List<(ClamiExpression Value, ClamiFlowPlace Place)> ElementValues { get; } = [];

    /// <summary>
    /// Gets the places that hand on the address of the variable.
    /// </summary>
    public List<ClamiFlowPass> AddressPasses { get; } = [];

    /// <summary>
    /// Gets the places that hand on the value of the variable, of an element of the array or of the result, which can
    /// be an address.
    /// </summary>
    public List<ClamiFlowPass> ValuePasses { get; } = [];

    /// <summary>
    /// Gets the sources that need no following, for example a <c>++</c>.
    /// </summary>
    public List<ClamiOriginSource> Direct { get; } = [];

    /// <summary>
    /// Gets the sources as in <see cref="Direct"/> for the memory that the variable points to.
    /// </summary>
    public List<ClamiOriginSource> ElementDirect { get; } = [];

    /// <summary>
    /// Gets the calls of the procedure.
    /// </summary>
    public List<(ClamiCall Call, ClamiFlowPlace Place)> Calls { get; } = [];

    /// <summary>
    /// Gets the parameters of each definition of the procedure.
    /// </summary>
    public List<ClamiFlowNode[]> Definitions { get; } = [];

    /// <summary>
    /// Gets or sets the procedure and the index of the parameter; null when the symbol is no parameter.
    /// </summary>
    public (ClamiFlowNode Procedure, int Index)? Parameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the variable has a size.
    /// </summary>
    public bool IsArray { get; set; }
}
