namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// Record sizes and field offsets of a HOB file.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md"/>
internal static class HobLayout
{
    public const int HeaderSize = 8;
    public const int HeaderUnknown04 = 0x04;

    public const int ObjectSize = 116;
    public const int ObjectNameSize = 16;
    public const int ObjectSceneRoot = 0x10;
    public const int ObjectParts = 0x14;
    public const int ObjectLodTables = 0x18;
    public const int ObjectPartNames = 0x28;
    public const int ObjectMeshDirectory = 0x2C;
    public const int ObjectAnchors = 0x30;
    public const int ObjectAlpha = 0x34;
    public const int ObjectReserved40 = 0x40;
    public const int ObjectBoundingRadius = 0x44;
    public const int ObjectBoundingRadiusSquared = 0x48;
    public const int ObjectBoundingSphereCenter = 0x4C;
    public const int ObjectShapes = 0x58;
    public const int ObjectBoundingBox = 0x5C;
    public const int LodCount = 4;

    public const int NodeSize = 132;
    public const int NodeNext = 0x00;
    public const int NodePrev = 0x04;
    public const int NodeParent = 0x08;
    public const int NodeChild = 0x0C;
    public const int NodeMesh = 0x10;
    public const int NodeUnused14 = 0x14;
    public const int NodeUnused18 = 0x18;
    public const int NodeMatrix = 0x1C;
    public const int NodeMatrixSize = 48;
    public const int NodeFlags = 0x4C;
    public const int NodeTranslate = 0x50;
    public const int NodeScale = 0x5C;
    public const int NodeQuaternion = 0x68;
    public const int NodeAltTranslate = 0x78;

    /// <summary>
    /// Deepest nesting of scene nodes the loader accepts (<c>OBJECT_MODEL_MAX_NODE_DEPTH</c>).
    /// </summary>
    public const int MaxNodeDepth = 64;

    /// <summary>
    /// A mesh record is the renderer's 68-byte <c>hal_object</c>; a 4-byte end word precedes it.
    /// </summary>
    public const int MeshSize = 68;
    public const int MeshEndWord = 4;
    public const int MeshNext = 0x00;
    public const int MeshPrev = 0x04;
    public const int MeshFlags = 0x0C;
    public const int MeshVertexCount = 0x14;
    public const int MeshNormalCount = 0x18;
    public const int MeshFaceChain = 0x20;
    public const int MeshPositions = 0x24;
    public const int MeshNormals = 0x28;
    public const int VertexSize = 8;

    public const int ChainSize = 16;
    public const int ChainNext = 0x00;
    public const int ChainPrev = 0x04;
    public const int ChainFaces = 0x08;
    public const int ChainFaceCount = 0x0C;

    public const int FaceHeaderSize = 12;
    public const int FaceFlags = 0x00;
    public const int FaceLayout = 0x04;
    public const int FaceReserved08 = 0x08;
    public const int FaceMaterial = 0x0A;
    public const int FaceLayoutUv = 0;
    public const int FaceLayoutNormals = 6;
    public const int FaceLayoutColors = 12;
    public const int FaceLayoutVertices = 18;
    public const int FaceLayoutSize = 24;

    public const int PartsHeaderSize = 4;
    public const int PartSize = 8;
    public const int PartNode = 0x04;
    public const int DirectoryEntrySize = 12;
    public const int DirectoryNameSize = 7;
    public const int PartNameSize = 10;
    public const int PartNameTextSize = 9;
    public const int PartNameIndex = 9;
    public const int AnchorHeaderSize = 8;
    public const int AnchorNameSize = 6;
    public const int AnchorPart = 6;
    public const int AnchorItems = 7;
    public const int AnchorItemSize = 36;
    public const int ShapeSize = 28;
    public const int ShapePart = 1;
    public const int ShapeMin = 0x04;
    public const int ShapeMax = 0x10;
    public const int ShapeEnd = 0xFF;

    /// <summary>
    /// A block position of a face's <c>layoutWord</c>, in bytes from the start of the face (<c>HOB_FACE_BLOCK</c>).
    /// </summary>
    public static int FaceBlock(long layoutWord, int shift) => (int)(((layoutWord >> shift) & 0x3F) * 4);

    /// <summary>
    /// Number of normal values the renderer reads for a face: one per corner when the face has a normal per
    /// corner and is lit or has a color per corner, else one.
    /// </summary>
    public static int NormalsRead(HobFaceAttributes flags, int corners) =>
        (flags & HobFaceAttributes.VertexNormals) != 0 &&
        (flags & (HobFaceAttributes.VertexColors | HobFaceAttributes.Lit)) != 0
            ? corners
            : 1;

    /// <summary>
    /// Number of colors the renderer reads for a face: one per corner or one for the face.
    /// </summary>
    public static int ColorsRead(HobFaceAttributes flags, int corners) =>
        (flags & HobFaceAttributes.VertexColors) != 0 ? corners : 1;

    /// <summary>
    /// Number of corners of a face: 4 for a quad, else 3.
    /// </summary>
    public static int Corners(HobFaceAttributes flags) => (flags & HobFaceAttributes.Quad) != 0 ? 4 : 3;
}
