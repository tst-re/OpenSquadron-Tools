namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// How serious a <see cref="SlbDiagnostic"/> is.
/// </summary>
public enum SlbSeverity
{
    /// <summary>The game reads the file, but something in it is suspicious or ignored.</summary>
    Warning,

    /// <summary>The file breaks a constraint of the format: the game reads it differently from what it says.</summary>
    Error,
}
