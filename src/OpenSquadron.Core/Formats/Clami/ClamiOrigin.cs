namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// Where a byte of preprocessed code comes from.
/// </summary>
/// <param name="File">The index of the file in <see cref="ClamiText.Files"/>.</param>
/// <param name="Line">The line in that file, from 1.</param>
/// <param name="Column">The column in that line, from 1.</param>
internal readonly record struct ClamiOrigin(int File, int Line, int Column);
