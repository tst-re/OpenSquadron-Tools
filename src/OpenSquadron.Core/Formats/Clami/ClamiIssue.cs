using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// A problem the lexer finds in CLAMI code.
/// </summary>
/// <param name="Severity">How serious the problem is.</param>
/// <param name="Code">The check's code, one of <see cref="SlbCodes"/>.</param>
/// <param name="Offset">The offset in the code where the problem is.</param>
/// <param name="Message">What the problem is.</param>
public sealed record ClamiIssue(SlbSeverity Severity, string Code, int Offset, string Message);
