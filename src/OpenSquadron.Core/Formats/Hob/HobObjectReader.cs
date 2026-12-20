using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using OpenSquadron.Core.Formats.Hmt;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// Reads one object of a file that the check has accepted.
/// </summary>
internal readonly ref struct HobObjectReader
{
    private readonly ReadOnlySpan<byte> data;
    private readonly Dictionary<long, HobMesh> meshes;
    private readonly string source;
    private readonly Dictionary<long, int> nodeIndexes = [];
    private readonly List<HobNode?> nodes = [];
    private readonly List<List<int>> children = [];

    /// <param name="data">The whole file.</param>
    /// <param name="meshes">The meshes read so far, by file offset, shared by all objects of the file.</param>
    /// <param name="source">What the bytes are, for error messages.</param>
    public HobObjectReader(ReadOnlySpan<byte> data, Dictionary<long, HobMesh> meshes, string source)
    {
        this.data = data;
        this.meshes = meshes;
        this.source = source;
    }

    public HobObject Read(long obj)
    {
        long root = U32(obj + HobLayout.ObjectSceneRoot);
        if (root != 0)
        {
            ReadNodes(root, -1);
        }

        var parts = new List<HobPart>();
        ushort partMeshCount = 0;
        long partTable = U32(obj + HobLayout.ObjectParts);
        if (partTable != 0)
        {
            int count = U16(partTable);
            partMeshCount = (ushort)U16(partTable + 2);
            for (int i = 0; i < count; ++i)
            {
                long part = partTable + HobLayout.PartsHeaderSize + ((long)HobLayout.PartSize * i);
                // Reader rule (stricter than the engine): the part's node is in this object's tree.
                if (!nodeIndexes.TryGetValue(U32(part + HobLayout.PartNode), out int nodeIndex))
                {
                    throw new InvalidDataException($"{source}: part node not in the object's scene tree.");
                }

                parts.Add(new HobPart((uint)U32(part), nodeIndex));
            }
        }

        var lods = new HobLodTable?[HobLayout.LodCount];
        for (int level = 0; level < HobLayout.LodCount; ++level)
        {
            long table = U32(obj + HobLayout.ObjectLodTables + (4 * level));
            if (table != 0)
            {
                lods[level] = ReadLodTable(table);
            }
        }

        return new HobObject
        {
            Name = Text(obj, HobLayout.ObjectNameSize),
            Nodes = nodes.Select(n => n!).ToArray(),
            Parts = parts,
            PartMeshCount = partMeshCount,
            LodTables = lods,
            MeshDirectory = ReadMeshDirectory(U32(obj + HobLayout.ObjectMeshDirectory)),
            PartNames = ReadPartNames(U32(obj + HobLayout.ObjectPartNames)),
            Anchors = ReadAnchors(U32(obj + HobLayout.ObjectAnchors)),
            Shapes = ReadShapes(U32(obj + HobLayout.ObjectShapes)),
            Alpha = F32(obj + HobLayout.ObjectAlpha),
            Reserved40 = (uint)U32(obj + HobLayout.ObjectReserved40),
            BoundingRadius = F32(obj + HobLayout.ObjectBoundingRadius),
            BoundingRadiusSquared = F32(obj + HobLayout.ObjectBoundingRadiusSquared),
            BoundingSphereCenter = Vector(obj + HobLayout.ObjectBoundingSphereCenter),
            BoundingBoxMin = Vector(obj + HobLayout.ObjectBoundingBox),
            BoundingBoxMax = Vector(obj + HobLayout.ObjectBoundingBox + 12),
        };
    }

    /// <summary>
    /// Reads a chain of sibling nodes and their subtrees in depth-first order.
    /// </summary>
    /// <returns>The indexes of the siblings.</returns>
    private List<int> ReadNodes(long node, int parentIndex)
    {
        var siblings = new List<int>();
        for (; node != 0; node = U32(node + HobLayout.NodeNext))
        {
            int index = nodes.Count;
            siblings.Add(index);
            nodeIndexes[node] = index;
            nodes.Add(null);
            children.Add([]);
            var meshChain = new List<HobMesh>();
            for (long mesh = U32(node + HobLayout.NodeMesh); mesh != 0; mesh = U32(mesh + HobLayout.MeshNext))
            {
                meshChain.Add(ReadMesh(mesh));
            }

            long child = U32(node + HobLayout.NodeChild);
            List<int> childIndexes = child != 0 ? ReadNodes(child, index) : [];
            nodes[index] = new HobNode
            {
                Offset = (int)node,
                ParentIndex = parentIndex,
                Children = childIndexes,
                Transform = new HobNodeTransform
                {
                    Flags = (HobNodeAttributes)U32(node + HobLayout.NodeFlags),
                    Translate = Vector(node + HobLayout.NodeTranslate),
                    Scale = Vector(node + HobLayout.NodeScale),
                    Rotation = new Quaternion(
                        F32(node + HobLayout.NodeQuaternion + 4), F32(node + HobLayout.NodeQuaternion + 8),
                        F32(node + HobLayout.NodeQuaternion + 12), F32(node + HobLayout.NodeQuaternion)),
                    AltTranslate = Vector(node + HobLayout.NodeAltTranslate),
                },
                Meshes = meshChain,
                Unused14 = (uint)U32(node + HobLayout.NodeUnused14),
                Unused18 = (uint)U32(node + HobLayout.NodeUnused18),
            };
        }

        return siblings;
    }

    private HobLodTable ReadLodTable(long table)
    {
        int groupCount = U16(table);
        var groups = new List<IReadOnlyList<HobMesh>>(groupCount);
        long slot = table + 4;
        for (int group = 0; group < groupCount; ++group, slot += 4)
        {
            var list = new List<HobMesh>();
            for (long mesh; (mesh = U32(slot)) != 0; slot += 4)
            {
                list.Add(ReadMesh(mesh));
            }

            groups.Add(list);
        }

        return new HobLodTable { MeshCount = (ushort)U16(table + 2), Groups = groups };
    }

    /// <summary>
    /// Reads a mesh once; a mesh reached again (a LOD 0 slot, a directory entry, also of another object of the
    /// file) is the same.
    /// </summary>
    private HobMesh ReadMesh(long mesh)
    {
        if (meshes.TryGetValue(mesh, out HobMesh? known))
        {
            return known;
        }

        long vertexCount = U32(mesh + HobLayout.MeshVertexCount);
        long normalCount = U32(mesh + HobLayout.MeshNormalCount);
        var faces = new List<HobFace>();
        for (long chain = U32(mesh + HobLayout.MeshFaceChain); chain != 0; chain = U32(chain + HobLayout.ChainNext))
        {
            long face = U32(chain + HobLayout.ChainFaces);
            long faceCount = U32(chain + HobLayout.ChainFaceCount);
            for (long i = 0; face != 0 && i < faceCount; ++i)
            {
                faces.Add(ReadFace(face));
                face += HobLayout.FaceBlock(U32(face + HobLayout.FaceLayout), HobLayout.FaceLayoutSize);
            }
        }

        var result = new HobMesh
        {
            Offset = (int)mesh,
            EndOffset = (int)U32(mesh - HobLayout.MeshEndWord),
            Flags = (uint)U32(mesh + HobLayout.MeshFlags),
            Positions = ReadVertices(U32(mesh + HobLayout.MeshPositions), vertexCount),
            Normals = ReadVertices(U32(mesh + HobLayout.MeshNormals), normalCount),
            Faces = faces,
        };
        meshes[mesh] = result;
        return result;
    }

    private HobVertex[] ReadVertices(long offset, long count)
    {
        var vertices = new HobVertex[count];
        for (long i = 0; i < count; ++i)
        {
            long at = offset + (HobLayout.VertexSize * i);
            vertices[i] = new HobVertex(S16(at), S16(at + 2), S16(at + 4), S16(at + 6));
        }

        return vertices;
    }

    private HobFace ReadFace(long face)
    {
        var flags = (HobFaceAttributes)U32(face + HobLayout.FaceFlags);
        long layout = U32(face + HobLayout.FaceLayout);
        int corners = HobLayout.Corners(flags);
        int normalCount = HobLayout.NormalsRead(flags, corners);
        int colorCount = HobLayout.ColorsRead(flags, corners);
        bool hasUv = (flags & HobFaceAttributes.Uv) != 0;
        long vertices = face + HobLayout.FaceBlock(layout, HobLayout.FaceLayoutVertices);
        long normals = face + HobLayout.FaceBlock(layout, HobLayout.FaceLayoutNormals);
        long colors = face + HobLayout.FaceBlock(layout, HobLayout.FaceLayoutColors);
        long uvs = face + HobLayout.FaceBlock(layout, HobLayout.FaceLayoutUv);

        var list = new HobCorner[corners];
        for (int i = 0; i < corners; ++i)
        {
            long color = colors + (4 * (colorCount == corners ? i : 0));
            list[i] = new HobCorner(
                (ushort)U16(vertices + (2 * i)),
                (ushort)U16(normals + (2 * (normalCount == corners ? i : 0))),
                new HobColor(data[(int)color], data[(int)color + 1], data[(int)color + 2], data[(int)color + 3]),
                hasUv ? S16(uvs + (4 * i)) : (short)0,
                hasUv ? S16(uvs + (4 * i) + 2) : (short)0);
        }

        return new HobFace
        {
            Offset = (int)face,
            Flags = flags,
            MaterialIndex = U16(face + HobLayout.FaceMaterial),
            Reserved08 = (ushort)U16(face + HobLayout.FaceReserved08),
            Corners = list,
        };
    }

    private List<HobMeshName> ReadMeshDirectory(long entry)
    {
        var list = new List<HobMeshName>();
        for (long mesh; (mesh = U32(entry)) != 0; entry += HobLayout.DirectoryEntrySize)
        {
            list.Add(new HobMeshName(Text(entry + 4, HobLayout.DirectoryNameSize), meshes[mesh]));
        }

        return list;
    }

    private List<HobPartName> ReadPartNames(long entry)
    {
        var list = new List<HobPartName>();
        for (; data[(int)entry] != 0; entry += HobLayout.PartNameSize)
        {
            list.Add(new HobPartName(
                Text(entry, HobLayout.PartNameTextSize), data[(int)entry + HobLayout.PartNameIndex]));
        }

        return list;
    }

    private List<HobAnchor> ReadAnchors(long entry)
    {
        var list = new List<HobAnchor>();
        while (data[(int)entry] != 0)
        {
            int itemCount = data[(int)entry + HobLayout.AnchorItems];
            var items = new HobAnchorItem[itemCount];
            for (int i = 0; i < itemCount; ++i)
            {
                long item = entry + HobLayout.AnchorHeaderSize + ((long)HobLayout.AnchorItemSize * i);
                items[i] = new HobAnchorItem(Vector(item), Vector(item + 12), Vector(item + 24));
            }

            list.Add(new HobAnchor(
                Text(entry, HobLayout.AnchorNameSize), data[(int)entry + HobLayout.AnchorPart], items));
            entry += HobLayout.AnchorHeaderSize + ((long)HobLayout.AnchorItemSize * itemCount);
        }

        return list;
    }

    private List<HobShape> ReadShapes(long entry)
    {
        var list = new List<HobShape>();
        for (; data[(int)entry + HobLayout.ShapePart] != HobLayout.ShapeEnd; entry += HobLayout.ShapeSize)
        {
            list.Add(new HobShape(
                data[(int)entry], data[(int)entry + HobLayout.ShapePart],
                Vector(entry + HobLayout.ShapeMin), Vector(entry + HobLayout.ShapeMax)));
        }

        return list;
    }

    private int U16(long offset) => HmtCheck.U16(data, offset);

    private long U32(long offset) => HmtCheck.U32(data, offset);

    private short S16(long offset) => BinaryPrimitives.ReadInt16LittleEndian(data[(int)offset..]);

    private float F32(long offset) => BinaryPrimitives.ReadSingleLittleEndian(data[(int)offset..]);

    private Vector3 Vector(long offset) => new(F32(offset), F32(offset + 4), F32(offset + 8));

    /// <summary>
    /// Reads a NUL-padded name field: the characters before the first NUL, or the whole field without one.
    /// </summary>
    private string Text(long offset, int fieldSize)
    {
        ReadOnlySpan<byte> field = data.Slice((int)offset, fieldSize);
        int length = field.IndexOf((byte)0);
        return Encoding.Latin1.GetString(length < 0 ? field : field[..length]);
    }
}
