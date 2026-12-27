using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// One place that uses a name.
/// </summary>
/// <param name="Kind">How the name is used.</param>
/// <param name="Location">Where the name is; for an object and for a field of a view, the first line of the record.
/// </param>
/// <param name="Text">The line of the place, without the blanks around it; a <c>#define</c> as the preprocessor
/// rewrites it.</param>
/// <param name="Views">The names of the views (<see cref="SlbGameView.Name"/>) in which the place has this meaning, in
/// the order of <see cref="SlbViewSet.Views"/>. A file that several views include or show as a layer is one place in
/// all of them.</param>
public sealed record ClamiUsage(
    ClamiUsageKind Kind, SlbLocation Location, string Text, IReadOnlyList<string> Views);
