using OpenSquadron.Core.Formats.Hmt;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// A HOB file: the meshes of one model or of a set of models (<c>&lt;model&gt;_HOB</c>). Engine: read by
/// <c>object_LoadModel_46FA6C</c> in <c>src/libs/roguepc/main/object/src/object_model.c</c>.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md"/>
public sealed class HobFile
{
    private HobFile(IReadOnlyList<HobObject> objects, uint unknown04)
    {
        Objects = objects;
        Unknown04 = unknown04;
    }

    /// <summary>
    /// Gets the objects, in stored order.
    /// </summary>
    public IReadOnlyList<HobObject> Objects { get; }

    /// <summary>
    /// Gets the stored <c>unk_04</c> field of the header, which the game's load path does not read.
    /// </summary>
    public uint Unknown04 { get; }

    /// <summary>
    /// Reads a HOB file and checks it as the engine's model loader does.
    /// </summary>
    /// <param name="data">The whole file.</param>
    /// <param name="materialCount">
    /// Number of materials of the model's HMT file (<see cref="HmtFile.Materials"/>); every face's material
    /// index is below it.
    /// </param>
    /// <param name="source">What the bytes are, for error messages, for example the resource name.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidDataException">
    /// The file breaks a rule of the format; the message names <paramref name="source"/> and the first problem,
    /// with the reason the engine's loader logs. One rule is the reader's own: the node of a part lies in the scene
    /// tree of the part's object (the engine checks only that it is a scene node of the file).
    /// </exception>
    public static HobFile Read(ReadOnlySpan<byte> data, int materialCount, string source)
    {
        string? error = HobCheck.Check(data, materialCount);
        if (error != null)
        {
            throw new InvalidDataException($"{source}: {error}.");
        }

        int objectCount = HmtCheck.U16(data, 0);
        var objects = new HobObject[objectCount];
        var meshes = new Dictionary<long, HobMesh>();
        for (int i = 0; i < objectCount; ++i)
        {
            long obj = HobLayout.HeaderSize + ((long)HobLayout.ObjectSize * i);
            objects[i] = new HobObjectReader(data, meshes, source).Read(obj);
        }

        return new HobFile(objects, (uint)HmtCheck.U32(data, HobLayout.HeaderUnknown04));
    }
}
