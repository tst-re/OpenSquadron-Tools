namespace OpenSquadron.Core.Formats.Hmt;

/// <summary>
/// A color stored as the bytes R, G, B, A.
/// </summary>
/// <param name="R">Red.</param>
/// <param name="G">Green.</param>
/// <param name="B">Blue.</param>
/// <param name="A">Alpha.</param>
public readonly record struct HmtColor(byte R, byte G, byte B, byte A);
