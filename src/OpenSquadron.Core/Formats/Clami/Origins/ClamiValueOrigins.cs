namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// The places one value can come from.
/// </summary>
/// <param name="Argument">The number of the argument in its call, from 1; 0 for the value of a variable.</param>
/// <param name="Parameter">The name of the parameter; empty for a builtin function and for a variable.</param>
/// <param name="Origins">The sources, each once, by kind and then by file, line and column.</param>
public sealed record ClamiValueOrigins(int Argument, string Parameter, IReadOnlyList<ClamiOriginSource> Origins);
