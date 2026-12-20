using OpenSquadron.Core.Tests.Formats.Hmt;

namespace OpenSquadron.Core.Tests.Formats.Hob;

/// <summary>
/// A synthetic HOB file built by the format document, independently of the code under test: one object with one
/// part, one scene node holding a quad and a triangle, and one LOD 1 mesh. Its faces use materials 0 and 1.
/// </summary>
internal static class HobSample
{
    public const int Object0 = 8;
    public const int Parts = 124;
    public const int PartNames = 136;
    public const int MeshDirectory = 148;
    public const int Anchors = 172;
    public const int Shapes = 220;
    public const int Lod0 = 276;
    public const int Lod1 = 288;
    public const int Node = 300;
    public const int Mesh = 436;
    public const int Mesh1 = 532;
    public const int Chain = 624;
    public const int Quad = 640;
    public const int Triangle = 684;
    public const int Chain1 = 720;
    public const int Triangle1 = 736;
    public const int Positions = 764;
    public const int Normals = 796;
    public const int Positions1 = 804;
    public const int Normals1 = 828;
    public const int Size = 836;

    /// <summary>
    /// Room after the file for the 70 nodes of the nesting test.
    /// </summary>
    public const int Capacity = Size + (70 * 132);

    /// <summary>
    /// Builds the file into a buffer of <see cref="Capacity"/> bytes; the file is the first <see cref="Size"/>.
    /// </summary>
    public static byte[] Build()
    {
        var hob = new byte[Capacity];
        Put16(hob, 0, 1);
        Put32(hob, 4, Mesh - 4);

        HmtSample.PutText(hob, Object0, "ship");
        Put32(hob, Object0 + 0x10, Node);
        Put32(hob, Object0 + 0x14, Parts);
        Put32(hob, Object0 + 0x18, Lod0);
        Put32(hob, Object0 + 0x1C, Lod1);
        Put32(hob, Object0 + 0x28, PartNames);
        Put32(hob, Object0 + 0x2C, MeshDirectory);
        Put32(hob, Object0 + 0x30, Anchors);
        Put32(hob, Object0 + 0x58, Shapes);

        Put16(hob, Parts, 1);
        Put16(hob, Parts + 2, 1);
        Put32(hob, Parts + 4 + 4, Node);

        HmtSample.PutText(hob, PartNames, "body");
        hob[PartNames + 9] = 0;

        Put32(hob, MeshDirectory, Mesh);
        HmtSample.PutText(hob, MeshDirectory + 4, "hull");

        HmtSample.PutText(hob, Anchors, "GUN");
        hob[Anchors + 6] = 0;
        hob[Anchors + 7] = 1;

        hob[Shapes + 28 + 1] = 0xFF;

        Put16(hob, Lod0, 1);
        Put32(hob, Lod0 + 4, Mesh);
        Put16(hob, Lod1, 1);
        Put32(hob, Lod1 + 4, Mesh1);

        Put32(hob, Node + 0x10, Mesh);

        PutMesh(hob, Mesh, 4, Chain, Positions, Normals);
        PutMesh(hob, Mesh1, 3, Chain1, Positions1, Normals1);

        Put32(hob, Chain + 0x08, Quad);
        Put32(hob, Chain + 0x0C, 2);

        // Textured quad with one color and one normal.
        Put32(hob, Quad, 0x2C);
        Put32(hob, Quad + 4, FaceLayout(28, 20, 24, 12, 44));
        Put16(hob, Quad + 10, 0);
        Put16(hob, Quad + 12, 0);
        Put16(hob, Quad + 14, 1);
        Put16(hob, Quad + 16, 2);
        Put16(hob, Quad + 18, 3);

        // Triangle with a color per corner and one normal.
        Put32(hob, Triangle, 0x10);
        Put32(hob, Triangle + 4, FaceLayout(0, 20, 24, 12, 36));
        Put16(hob, Triangle + 10, 1);
        Put16(hob, Triangle + 12, 3);
        Put16(hob, Triangle + 14, 2);
        Put16(hob, Triangle + 16, 1);

        Put32(hob, Chain1 + 0x08, Triangle1);
        Put32(hob, Chain1 + 0x0C, 1);
        Put32(hob, Triangle1, 0);
        Put32(hob, Triangle1 + 4, FaceLayout(0, 20, 24, 12, 28));
        Put16(hob, Triangle1 + 12, 0);
        Put16(hob, Triangle1 + 14, 1);
        Put16(hob, Triangle1 + 16, 2);
        return hob;
    }

    /// <summary>
    /// The <c>layoutWord</c> of a face: block offsets in bytes.
    /// </summary>
    public static uint FaceLayout(int uvs, int normals, int colors, int vertices, int size) =>
        (uint)(uvs / 4) | ((uint)(normals / 4) << 6) | ((uint)(colors / 4) << 12) | ((uint)(vertices / 4) << 18) |
        ((uint)(size / 4) << 24);

    public static void Put16(byte[] data, int offset, int value) => HmtSample.Put16(data, offset, value);

    public static void Put32(byte[] data, int offset, long value) => HmtSample.Put32(data, offset, value);

    private static void PutMesh(byte[] hob, int mesh, int vertexCount, int chain, int positions, int normals)
    {
        Put32(hob, mesh - 4, Size);
        Put32(hob, mesh + 0x14, vertexCount);
        Put32(hob, mesh + 0x18, 1);
        Put32(hob, mesh + 0x20, chain);
        Put32(hob, mesh + 0x24, positions);
        Put32(hob, mesh + 0x28, normals);
    }
}
