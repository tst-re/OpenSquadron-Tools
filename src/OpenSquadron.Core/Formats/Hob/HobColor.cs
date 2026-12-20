namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A color of a face, stored as the bytes R, G, B, A.
/// </summary>
/// <param name="R">Red.</param>
/// <param name="G">Green.</param>
/// <param name="B">Blue.</param>
/// <param name="A">Alpha.</param>
public readonly record struct HobColor(byte R, byte G, byte B, byte A);
