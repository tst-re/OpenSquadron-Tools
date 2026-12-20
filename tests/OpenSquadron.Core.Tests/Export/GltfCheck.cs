using System.Buffers.Binary;
using System.Text.Json;

namespace OpenSquadron.Core.Tests.Export;

/// <summary>
/// Checks a glTF file against the rules of the glTF 2.0 specification that a writer can break: indexes in range,
/// accessors inside their buffer views and views inside the buffer, alignment, matching attribute counts, triangle
/// indices below the vertex count, POSITION min and max equal to the data, unit normals and rotations, a node
/// tree without cycles, and <c>extensionsUsed</c> naming the extensions used.
/// </summary>
internal static class GltfCheck
{
    private static readonly Dictionary<string, int> Components = new()
    {
        ["SCALAR"] = 1,
        ["VEC2"] = 2,
        ["VEC3"] = 3,
        ["VEC4"] = 4,
    };

    public static JsonElement Validate(byte[] json, byte[] buffer)
    {
        using var document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement.Clone();
        Assert.Equal("2.0", root.GetProperty("asset").GetProperty("version").GetString());

        JsonElement[] nodes = Array(root, "nodes");
        JsonElement[] meshes = Array(root, "meshes");
        JsonElement[] accessors = Array(root, "accessors");
        JsonElement[] views = Array(root, "bufferViews");
        JsonElement[] buffers = Array(root, "buffers");
        JsonElement[] materials = Array(root, "materials");
        JsonElement[] textures = Array(root, "textures");

        if (buffers.Length > 0)
        {
            Assert.Single(buffers);
            Assert.Equal(buffer.Length, buffers[0].GetProperty("byteLength").GetInt32());
            Assert.True(buffer.Length > 0);
        }
        else
        {
            Assert.Empty(buffer);
            Assert.Empty(accessors);
        }

        foreach (JsonElement view in views)
        {
            Assert.Equal(0, view.GetProperty("buffer").GetInt32());
            int offset = view.GetProperty("byteOffset").GetInt32();
            Assert.True(offset % 4 == 0 && offset + view.GetProperty("byteLength").GetInt32() <= buffer.Length);
        }

        foreach (JsonElement accessor in accessors)
        {
            JsonElement view = views[Index(accessor, "bufferView", views.Length)];
            int size = ComponentSize(accessor.GetProperty("componentType").GetInt32());
            int needed = size * Components[accessor.GetProperty("type").GetString()!] *
                accessor.GetProperty("count").GetInt32();
            Assert.True(needed <= view.GetProperty("byteLength").GetInt32());
        }

        // Every node has at most one parent, the scene roots have none, and there is no cycle.
        var parent = new int[nodes.Length];
        System.Array.Fill(parent, -1);
        for (int n = 0; n < nodes.Length; ++n)
        {
            foreach (JsonElement child in Array(nodes[n], "children"))
            {
                int c = child.GetInt32();
                Assert.InRange(c, 0, nodes.Length - 1);
                Assert.Equal(-1, parent[c]);
                parent[c] = n;
            }
        }

        JsonElement scene = Array(root, "scenes")[Index(root, "scene", 1)];
        foreach (JsonElement top in Array(scene, "nodes"))
        {
            Assert.Equal(-1, parent[top.GetInt32()]);
        }

        for (int n = 0; n < nodes.Length; ++n)
        {
            int depth = 0;
            for (int p = parent[n]; p >= 0; p = parent[p])
            {
                Assert.True(++depth <= nodes.Length, "The node tree has a cycle.");
            }

            if (nodes[n].TryGetProperty("rotation", out JsonElement rotation))
            {
                double length = Math.Sqrt(rotation.EnumerateArray().Sum(v => v.GetDouble() * v.GetDouble()));
                Assert.Equal(1, length, 5);
            }

            if (nodes[n].TryGetProperty("mesh", out _))
            {
                Index(nodes[n], "mesh", meshes.Length);
            }
        }

        bool unlit = false;
        foreach (JsonElement material in materials)
        {
            JsonElement pbr = material.GetProperty("pbrMetallicRoughness");
            if (pbr.TryGetProperty("baseColorTexture", out JsonElement texture))
            {
                Index(texture, "index", textures.Length);
            }

            unlit |= material.TryGetProperty("extensions", out JsonElement extensions) &&
                extensions.TryGetProperty("KHR_materials_unlit", out _);
        }

        string[] used = [.. Array(root, "extensionsUsed").Select(e => e.GetString()!)];
        Assert.Equal(unlit ? ["KHR_materials_unlit"] : [], used);

        foreach (JsonElement texture in textures)
        {
            Index(texture, "sampler", Array(root, "samplers").Length);
            Index(texture, "source", Array(root, "images").Length);
        }

        foreach (JsonElement mesh in meshes)
        {
            foreach (JsonElement primitive in Array(mesh, "primitives"))
            {
                CheckPrimitive(primitive, accessors, views, buffer, materials.Length);
            }
        }

        return root;
    }

    private static void CheckPrimitive(
        JsonElement primitive, JsonElement[] accessors, JsonElement[] views, byte[] buffer, int materialCount)
    {
        Index(primitive, "material", materialCount);
        JsonElement attributes = primitive.GetProperty("attributes");
        JsonElement position = accessors[Index(attributes, "POSITION", accessors.Length)];
        int count = position.GetProperty("count").GetInt32();
        foreach (JsonProperty attribute in attributes.EnumerateObject())
        {
            Assert.Equal(count, accessors[attribute.Value.GetInt32()].GetProperty("count").GetInt32());
        }

        float[] positions = Floats(position, views, buffer);
        for (int axis = 0; axis < 3; ++axis)
        {
            IEnumerable<float> values = positions.Where((_, i) => i % 3 == axis);
            Assert.Equal(values.Min(), position.GetProperty("min")[axis].GetSingle());
            Assert.Equal(values.Max(), position.GetProperty("max")[axis].GetSingle());
        }

        float[] normals = Floats(accessors[Index(attributes, "NORMAL", accessors.Length)], views, buffer);
        for (int i = 0; i < count; ++i)
        {
            float x = normals[3 * i], y = normals[(3 * i) + 1], z = normals[(3 * i) + 2];
            Assert.Equal(1f, MathF.Sqrt((x * x) + (y * y) + (z * z)), 3);
        }

        JsonElement indices = accessors[Index(primitive, "indices", accessors.Length)];
        int indexCount = indices.GetProperty("count").GetInt32();
        Assert.True(indexCount > 0 && indexCount % 3 == 0);
        int type = indices.GetProperty("componentType").GetInt32();
        Assert.Equal(count > ushort.MaxValue ? 5125 : 5123, type);
        int start = views[indices.GetProperty("bufferView").GetInt32()].GetProperty("byteOffset").GetInt32();
        for (int i = 0; i < indexCount; ++i)
        {
            long index = type == 5123
                ? BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(start + (2 * i)))
                : BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(start + (4 * i)));
            Assert.True(index < count);
        }
    }

    public static float[] Floats(JsonElement accessor, JsonElement[] views, byte[] buffer)
    {
        Assert.Equal(5126, accessor.GetProperty("componentType").GetInt32());
        int length = accessor.GetProperty("count").GetInt32() * Components[accessor.GetProperty("type").GetString()!];
        int start = views[accessor.GetProperty("bufferView").GetInt32()].GetProperty("byteOffset").GetInt32();
        var values = new float[length];
        for (int i = 0; i < length; ++i)
        {
            values[i] = BinaryPrimitives.ReadSingleLittleEndian(buffer.AsSpan(start + (4 * i)));
            Assert.True(float.IsFinite(values[i]));
        }

        return values;
    }

    public static JsonElement[] Array(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement array) ? [.. array.EnumerateArray()] : [];

    private static int Index(JsonElement element, string name, int count)
    {
        int index = element.GetProperty(name).GetInt32();
        Assert.InRange(index, 0, count - 1);
        return index;
    }

    private static int ComponentSize(int componentType) => componentType switch
    {
        5121 => 1,
        5123 => 2,
        5125 or 5126 => 4,
        _ => throw new InvalidDataException($"Unexpected component type {componentType}."),
    };
}
