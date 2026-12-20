namespace OpenSquadron.Core.Export;

/// <summary>
/// The accessor indexes of one primitive in a file of <see cref="GltfWriter"/>.
/// </summary>
/// <param name="Position">The <c>POSITION</c> accessor.</param>
/// <param name="Normal">The <c>NORMAL</c> accessor.</param>
/// <param name="Color">The <c>COLOR_0</c> accessor.</param>
/// <param name="Uv">The <c>TEXCOORD_0</c> accessor; null for an untextured material.</param>
/// <param name="Indices">The accessor of the triangle indices.</param>
internal readonly record struct GltfPrimitiveAccessors(int Position, int Normal, int Color, int? Uv, int Indices);
