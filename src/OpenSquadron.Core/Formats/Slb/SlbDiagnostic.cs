namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A problem found in an SLB file or a script.
/// </summary>
/// <param name="Severity">How serious the problem is.</param>
/// <param name="Code">The code of the check, for example <c>SLB001</c>; the codes are listed in the tool document.
/// </param>
/// <param name="Location">Where the problem is.</param>
/// <param name="Message">What the problem is, one sentence.</param>
/// <param name="IncludedFrom">For a problem in an included file: where the first <c>#include</c> of the chain is;
/// otherwise null.</param>
public sealed record SlbDiagnostic(
    SlbSeverity Severity, string Code, SlbLocation Location, string Message, SlbLocation? IncludedFrom = null)
{
    /// <summary>
    /// Formats the problem as <c>path:line:column: error CODE: message</c>.
    /// </summary>
    /// <returns>The line.</returns>
    public override string ToString()
    {
        string severity = Severity == SlbSeverity.Error ? "error" : "warning";
        string from = IncludedFrom is SlbLocation include ? $" (included from {include})" : "";
        return $"{Location}: {severity} {Code}: {Message}{from}";
    }
}
