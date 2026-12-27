using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// One place a value can come from.
/// </summary>
/// <param name="Kind">The kind of source.</param>
/// <param name="Location">Where the source is.</param>
/// <param name="Text">The number, string, name or call, on one line.</param>
public sealed record ClamiOriginSource(ClamiOriginKind Kind, SlbLocation Location, string Text);
