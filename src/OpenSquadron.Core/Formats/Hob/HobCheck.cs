using OpenSquadron.Core.Formats.Hmt;

namespace OpenSquadron.Core.Formats.Hob;

/// <summary>
/// The rules a valid HOB file meets, as the engine's <c>object_CheckHob</c>
/// (<c>src/libs/roguepc/main/object/src/object_model_check.c</c>) checks them, with the same reasons.
/// </summary>
/// <remarks>
/// The engine turns the file's offsets into pointers in place, so the check also keeps a map of the bytes the
/// loader rewrites and the bytes it reads: nothing may be rewritten twice or be both rewritten and read. That
/// rule finds every loop and every record shared by two lists, and this reader keeps it so that it accepts
/// exactly the files the engine accepts.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#constraints">HOB format: constraints</seealso>
internal sealed class HobCheck
{
    private readonly byte[] data;
    private readonly long size;
    private readonly int matCount;
    private readonly bool[] claimed; // bytes the loader or the renderer rewrites
    private readonly bool[] read; // bytes the loader reads as counts, links, end markers or transforms
    private readonly bool[] meshes; // starts of the meshes the loader loads
    private readonly bool[] nodes; // starts of the scene nodes the loader loads
    private int partCount;

    private HobCheck(byte[] data, int matCount)
    {
        this.data = data;
        size = data.Length;
        this.matCount = matCount;
        claimed = new bool[data.Length];
        read = new bool[data.Length];
        meshes = new bool[data.Length];
        nodes = new bool[data.Length];
    }

    /// <summary>
    /// Finds the first problem of a HOB file.
    /// </summary>
    /// <param name="data">The whole file.</param>
    /// <param name="matCount">Number of materials of the model's HMT file.</param>
    /// <returns>The reason, or null when the file is valid.</returns>
    public static string? Check(ReadOnlySpan<byte> data, int matCount)
    {
        if (data.Length < HobLayout.HeaderSize)
        {
            return "file shorter than its header";
        }

        int objectCount = HmtCheck.U16(data, 0);
        if (!HmtCheck.Fits(data.Length, HobLayout.HeaderSize, (long)HobLayout.ObjectSize * objectCount))
        {
            return "object table outside the file";
        }

        return new HobCheck(data.ToArray(), matCount).Run(objectCount);
    }

    private string? Run(int objectCount)
    {
        // The loader writes the header region's object records too.
        Claim(0, HobLayout.HeaderSize + ((long)HobLayout.ObjectSize * objectCount));
        string? error = null;
        for (int i = 0; i < objectCount && error == null; ++i)
        {
            error = CheckLoadedRecords(ObjectAt(i));
        }

        // Nothing the loader reads may be rewritten by another record before or after.
        for (long i = 0; i < size && error == null; ++i)
        {
            if (claimed[i] && read[i])
            {
                error = "records overlap";
            }
        }

        for (int i = 0; i < objectCount && error == null; ++i)
        {
            error = CheckReadTables(ObjectAt(i));
        }

        return error;
    }

    private static long ObjectAt(int index) => HobLayout.HeaderSize + ((long)HobLayout.ObjectSize * index);

    private int U16(long offset) => HmtCheck.U16(data, offset);

    private long U32(long offset) => HmtCheck.U32(data, offset);

    private bool Fits(long offset, long length) => HmtCheck.Fits(size, offset, length);

    /// <summary>
    /// Whether every byte of the range is inside the file and not rewritten by another record.
    /// </summary>
    private bool IsUnclaimed(long offset, long length)
    {
        if (!Fits(offset, length))
        {
            return false;
        }

        for (long i = 0; i < length; ++i)
        {
            if (claimed[offset + i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Claims a record the loader rewrites; false when it is outside the file or overlaps one claimed before, so
    /// nothing is rewritten twice and no list loops.
    /// </summary>
    private bool Claim(long offset, long length)
    {
        if (!IsUnclaimed(offset, length))
        {
            return false;
        }

        Array.Fill(claimed, true, (int)offset, (int)length);
        return true;
    }

    /// <summary>
    /// Marks bytes the loader reads; false when they are outside the file.
    /// </summary>
    private bool MarkRead(long offset, long length)
    {
        if (!Fits(offset, length))
        {
            return false;
        }

        Array.Fill(read, true, (int)offset, (int)length);
        return true;
    }

    /// <summary>
    /// A pointer word the loader rebases only when it is not 0: claimed when set, read when 0.
    /// </summary>
    private bool ClaimLink(long offset) => U32(offset) != 0 ? Claim(offset, 4) : MarkRead(offset, 4);

    private bool IsMesh(long offset) => offset >= HobLayout.MeshEndWord && Fits(offset, HobLayout.MeshSize);

    private string? CheckFace(long face, long faceSize, long vertexCount, long normalCount)
    {
        var flags = (HobFaceAttributes)U32(face + HobLayout.FaceFlags);
        long layout = U32(face + HobLayout.FaceLayout);
        int corners = HobLayout.Corners(flags);
        int vertices = HobLayout.FaceBlock(layout, HobLayout.FaceLayoutVertices);
        int normals = HobLayout.FaceBlock(layout, HobLayout.FaceLayoutNormals);
        int colors = HobLayout.FaceBlock(layout, HobLayout.FaceLayoutColors);
        int uvs = HobLayout.FaceBlock(layout, HobLayout.FaceLayoutUv);

        if (U16(face + HobLayout.FaceMaterial) >= matCount)
        {
            return "face material index outside the material table";
        }

        // The renderer reads one normal and one color for every face, and one per corner in these cases.
        int readNormals = HobLayout.NormalsRead(flags, corners);
        int colorCount = HobLayout.ColorsRead(flags, corners);
        if (vertices + (2 * corners) > faceSize || normals + (2 * readNormals) > faceSize ||
            colors + (4 * colorCount) > faceSize ||
            ((flags & HobFaceAttributes.Uv) != 0 && uvs + (4 * corners) > faceSize))
        {
            return "face block outside the face";
        }

        for (int i = 0; i < corners; ++i)
        {
            if (U16(face + vertices + (2 * i)) >= vertexCount)
            {
                return "face vertex index outside the mesh";
            }
        }

        // Lighting reads the mesh normals that a lit face names.
        if ((flags & HobFaceAttributes.Lit) != 0)
        {
            int named = (flags & HobFaceAttributes.VertexNormals) != 0 ? corners : 1;
            for (int i = 0; i < named; ++i)
            {
                if (U16(face + normals + (2 * i)) >= normalCount)
                {
                    return "face normal index outside the mesh";
                }
            }
        }

        return null;
    }

    private string? CheckFaceChain(long chain, long vertexCount, long normalCount)
    {
        while (chain != 0)
        {
            if (!Fits(chain, HobLayout.ChainSize) || !ClaimLink(chain + HobLayout.ChainNext) ||
                !ClaimLink(chain + HobLayout.ChainPrev) || !ClaimLink(chain + HobLayout.ChainFaces) ||
                !MarkRead(chain + HobLayout.ChainFaceCount, 4))
            {
                return "face chain outside the file or overlaps another record";
            }

            long link = U32(chain + HobLayout.ChainPrev);
            if (link != 0 && !Fits(link, HobLayout.ChainSize))
            {
                return "face chain outside the file or overlaps another record";
            }

            long face = U32(chain + HobLayout.ChainFaces);
            long faceCount = U32(chain + HobLayout.ChainFaceCount);
            if (faceCount != 0 && face == 0)
            {
                return "face chain without faces";
            }

            for (long i = 0; face != 0 && i < faceCount; ++i)
            {
                if (!Fits(face, HobLayout.FaceHeaderSize))
                {
                    return "face outside the file or overlaps another record";
                }

                int faceSize = HobLayout.FaceBlock(U32(face + HobLayout.FaceLayout), HobLayout.FaceLayoutSize);
                if (faceSize < HobLayout.FaceHeaderSize || !Claim(face, faceSize))
                {
                    return "face outside the file or overlaps another record";
                }

                string? error = CheckFace(face, faceSize, vertexCount, normalCount);
                if (error != null)
                {
                    return error;
                }

                face += faceSize;
            }

            chain = U32(chain + HobLayout.ChainNext);
        }

        return null;
    }

    /// <summary>
    /// Checks one mesh, and with <paramref name="followNext"/> the meshes chained after it.
    /// </summary>
    private string? CheckMesh(long mesh, bool followNext)
    {
        while (mesh != 0)
        {
            if (!IsMesh(mesh) || !Claim(mesh - HobLayout.MeshEndWord, HobLayout.MeshEndWord + HobLayout.MeshSize))
            {
                return "mesh outside the file or overlaps another record";
            }

            meshes[mesh] = true;
            long meshEnd = U32(mesh - HobLayout.MeshEndWord);
            if (meshEnd < mesh || meshEnd > size)
            {
                return "mesh end outside the file";
            }

            long link = U32(mesh + HobLayout.MeshPrev);
            if (link != 0 && !IsMesh(link))
            {
                return "mesh outside the file or overlaps another record";
            }

            long vertexCount = U32(mesh + HobLayout.MeshVertexCount);
            long normalCount = U32(mesh + HobLayout.MeshNormalCount);
            long positions = U32(mesh + HobLayout.MeshPositions);
            long normals = U32(mesh + HobLayout.MeshNormals);
            if ((vertexCount != 0 && positions == 0) || !Fits(positions, HobLayout.VertexSize * vertexCount) ||
                (normalCount != 0 && normals == 0) || !Fits(normals, HobLayout.VertexSize * normalCount))
            {
                return "mesh vertex array outside the file";
            }

            string? error = CheckFaceChain(U32(mesh + HobLayout.MeshFaceChain), vertexCount, normalCount);
            if (error != null)
            {
                return error;
            }

            if (!followNext)
            {
                break;
            }

            mesh = U32(mesh + HobLayout.MeshNext);
        }

        return null;
    }

    private string? CheckNodes(long node, int depth)
    {
        if (depth >= HobLayout.MaxNodeDepth)
        {
            return "scene nodes nested too deep";
        }

        while (node != 0)
        {
            // The links are rebased when set and the matrix is built; the rest is read.
            if (!Fits(node, HobLayout.NodeSize) || !Claim(node + HobLayout.NodeMatrix, HobLayout.NodeMatrixSize) ||
                !MarkRead(node + HobLayout.NodeMatrix - 8, 8) ||
                !MarkRead(
                    node + HobLayout.NodeMatrix + HobLayout.NodeMatrixSize,
                    HobLayout.NodeSize - HobLayout.NodeMatrix - HobLayout.NodeMatrixSize))
            {
                return "scene node outside the file or overlaps another record";
            }

            for (int i = HobLayout.NodeNext; i <= HobLayout.NodeMesh; i += 4)
            {
                if (!ClaimLink(node + i))
                {
                    return "scene node outside the file or overlaps another record";
                }
            }

            nodes[node] = true;
            for (int i = HobLayout.NodePrev; i <= HobLayout.NodeParent; i += 4)
            {
                long link = U32(node + i);
                if (link != 0 && !Fits(link, HobLayout.NodeSize))
                {
                    return "scene node outside the file or overlaps another record";
                }
            }

            string? error = CheckMesh(U32(node + HobLayout.NodeMesh), followNext: true);
            if (error != null)
            {
                return error;
            }

            long child = U32(node + HobLayout.NodeChild);
            if (child != 0)
            {
                error = CheckNodes(child, depth + 1);
                if (error != null)
                {
                    return error;
                }
            }

            node = U32(node + HobLayout.NodeNext);
        }

        return null;
    }

    /// <summary>
    /// Claims a LOD table; levels 1 to 3 load their meshes one by one, level 0 is loaded through the scene tree.
    /// </summary>
    private string? CheckLodTable(long table, bool isLod0)
    {
        if (!MarkRead(table, 4))
        {
            return "LOD table outside the file or overlaps another record";
        }

        // The slots are rebased; the end markers are read.
        int groupCount = U16(table);
        long slot = table + 4;
        for (int group = 0; group < groupCount; ++group)
        {
            long mesh;
            do
            {
                if (!Fits(slot, 4) || !ClaimLink(slot))
                {
                    return "LOD table outside the file or overlaps another record";
                }

                mesh = U32(slot);
                slot += 4;
            }
            while (mesh != 0);
        }

        if (isLod0)
        {
            return null;
        }

        slot = table + 4;
        for (int group = 0; group < groupCount; ++group, slot += 4)
        {
            for (long mesh; (mesh = U32(slot)) != 0; slot += 4)
            {
                string? error = CheckMesh(mesh, followNext: false);
                if (error != null)
                {
                    return error;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// First pass over an object: the records the loader rewrites.
    /// </summary>
    private string? CheckLoadedRecords(long obj)
    {
        long parts = U32(obj + HobLayout.ObjectParts);
        if (parts != 0)
        {
            if (!Fits(parts, HobLayout.PartsHeaderSize))
            {
                return "part table outside the file or overlaps another record";
            }

            int count = U16(parts);
            if (!MarkRead(parts, HobLayout.PartsHeaderSize) ||
                !Fits(parts, HobLayout.PartsHeaderSize + ((long)HobLayout.PartSize * count)))
            {
                return "part table outside the file or overlaps another record";
            }

            // The links of every part are read and its node rebased, also when it is 0.
            for (int i = 0; i < count; ++i)
            {
                long part = parts + HobLayout.PartsHeaderSize + ((long)HobLayout.PartSize * i);
                if (!MarkRead(part, 4) || !Claim(part + HobLayout.PartNode, 4))
                {
                    return "part table outside the file or overlaps another record";
                }
            }
        }

        // The mesh word of each entry is rebased and its name read; of the end entry only the mesh word is read.
        long entry = U32(obj + HobLayout.ObjectMeshDirectory);
        while (true)
        {
            if (entry == 0 || !Fits(entry, 4) || !ClaimLink(entry))
            {
                return "mesh directory outside the file or overlaps another record";
            }

            if (U32(entry) == 0)
            {
                break;
            }

            if (!MarkRead(entry + 4, HobLayout.DirectoryEntrySize - 4))
            {
                return "mesh directory outside the file or overlaps another record";
            }

            entry += HobLayout.DirectoryEntrySize;
        }

        for (int i = 0; i < HobLayout.LodCount; ++i)
        {
            long table = U32(obj + HobLayout.ObjectLodTables + (4 * i));
            if (table != 0)
            {
                string? error = CheckLodTable(table, i == 0);
                if (error != null)
                {
                    return error;
                }
            }
        }

        return CheckNodes(U32(obj + HobLayout.ObjectSceneRoot), 0);
    }

    /// <summary>
    /// Second pass over an object: the tables later code reads, which no rewritten record may cover, and the
    /// references that must name records the loader loaded.
    /// </summary>
    private string? CheckReadTables(long obj)
    {
        partCount = 0;
        long parts = U32(obj + HobLayout.ObjectParts);
        if (parts != 0)
        {
            partCount = U16(parts);
            for (int i = 0; i < partCount; ++i)
            {
                long part = parts + HobLayout.PartsHeaderSize + ((long)HobLayout.PartSize * i);
                long node = U32(part + HobLayout.PartNode);
                if (node >= size || !nodes[node])
                {
                    return "part node not in the scene tree";
                }
            }
        }

        long entry;
        long mesh;
        for (entry = U32(obj + HobLayout.ObjectMeshDirectory); (mesh = U32(entry)) != 0;
             entry += HobLayout.DirectoryEntrySize)
        {
            if (mesh >= size || !meshes[mesh])
            {
                return "mesh directory entry not a loaded mesh";
            }
        }

        entry = U32(obj + HobLayout.ObjectLodTables);
        if (entry != 0)
        {
            int groupCount = U16(entry);
            entry += 4;
            for (int i = 0; i < groupCount; ++i, entry += 4)
            {
                for (; (mesh = U32(entry)) != 0; entry += 4)
                {
                    if (mesh >= size || !meshes[mesh])
                    {
                        return "LOD 0 mesh not in the scene tree";
                    }
                }
            }
        }

        return CheckPartNames(U32(obj + HobLayout.ObjectPartNames)) ??
               CheckAnchors(U32(obj + HobLayout.ObjectAnchors)) ??
               CheckShapes(U32(obj + HobLayout.ObjectShapes));
    }

    private string? CheckPartNames(long entry)
    {
        while (true)
        {
            if (entry == 0 || !IsUnclaimed(entry, 1))
            {
                return "part name table outside the file or overlaps another record";
            }

            if (data[entry] == 0)
            {
                return null;
            }

            if (!IsUnclaimed(entry, HobLayout.PartNameSize))
            {
                return "part name table outside the file or overlaps another record";
            }

            if (data[entry + HobLayout.PartNameIndex] >= partCount)
            {
                return "part index outside the part table";
            }

            entry += HobLayout.PartNameSize;
        }
    }

    private string? CheckAnchors(long entry)
    {
        while (true)
        {
            if (entry == 0 || !IsUnclaimed(entry, 1))
            {
                return "anchor table outside the file or overlaps another record";
            }

            if (data[entry] == 0)
            {
                return null;
            }

            if (!IsUnclaimed(entry, HobLayout.AnchorHeaderSize))
            {
                return "anchor table outside the file or overlaps another record";
            }

            long length = HobLayout.AnchorHeaderSize + (HobLayout.AnchorItemSize * data[entry + HobLayout.AnchorItems]);
            if (!IsUnclaimed(entry, length))
            {
                return "anchor table outside the file or overlaps another record";
            }

            if (data[entry + HobLayout.AnchorPart] >= partCount)
            {
                return "part index outside the part table";
            }

            entry += length;
        }
    }

    private string? CheckShapes(long entry)
    {
        while (true)
        {
            if (entry == 0 || !IsUnclaimed(entry, 2))
            {
                return "shape table outside the file or overlaps another record";
            }

            if (data[entry + HobLayout.ShapePart] == HobLayout.ShapeEnd)
            {
                return null;
            }

            if (!IsUnclaimed(entry, HobLayout.ShapeSize))
            {
                return "shape table outside the file or overlaps another record";
            }

            if (data[entry + HobLayout.ShapePart] >= partCount)
            {
                return "part index outside the part table";
            }

            entry += HobLayout.ShapeSize;
        }
    }
}
