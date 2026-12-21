using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// What <see cref="SlbChecker"/> found in one file.
/// </summary>
/// <param name="File">The file checked.</param>
/// <param name="View">The view read from an SLB file; null for a script file.</param>
/// <param name="Diagnostics">The problems found, each once, in the order found.</param>
/// <param name="KeyedStrings">The <c>/KEY/fallback</c> texts of the file and of the files its scripts include.</param>
public sealed record SlbCheckResult(
    GameFile File,
    SlbFile? View,
    IReadOnlyList<SlbDiagnostic> Diagnostics,
    IReadOnlyList<SlbKeyedString> KeyedStrings)
{
    /// <summary>
    /// Gets the number of errors.
    /// </summary>
    public int ErrorCount => Diagnostics.Count(d => d.Severity == SlbSeverity.Error);

    /// <summary>
    /// Gets the number of warnings.
    /// </summary>
    public int WarningCount => Diagnostics.Count(d => d.Severity == SlbSeverity.Warning);
}
