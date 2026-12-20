namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// An entry of an object's mesh directory: a mesh that game code looks up by name.
/// </summary>
/// <param name="Name">The name, at most 7 characters.</param>
/// <param name="Mesh">The mesh, one of those the object loads.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#mesh-directory">HOB format: mesh directory</seealso>
public sealed record HobMeshName(string Name, HobMesh Mesh);
