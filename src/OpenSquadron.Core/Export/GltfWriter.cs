using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;

namespace OpenSquadron.Core.Export;

/// <summary>
/// Writes a <see cref="ModelScene"/> as glTF 2.0: a JSON file, a binary buffer file and PNG images referenced by
/// relative URIs. Unlit materials use the extension <c>KHR_materials_unlit</c>.
/// </summary>
/// <seealso href="https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html">glTF 2.0 specification</seealso>
public static class GltfWriter
{
    private const string UnlitExtension = "KHR_materials_unlit";

    private const int ArrayBuffer = 34962;
    private const int ElementArrayBuffer = 34963;
    private const int UnsignedByte = 5121;
    private const int UnsignedShort = 5123;
    private const int UnsignedInt = 5125;
    private const int Float = 5126;
    private const int Linear = 9729;
    private const int Repeat = 10497;
    private const int ClampToEdge = 33071;

    /// <summary>
    /// Writes a scene.
    /// </summary>
    /// <param name="scene">The scene.</param>
    /// <param name="bufferUri">The URI of the binary buffer relative to the JSON file, for example
    /// <c>model.bin</c>.</param>
    /// <param name="textureFolder">The folder of the images relative to the JSON file, for example
    /// <c>textures</c>; the image URIs are <c>textureFolder/FileName</c>.</param>
    /// <returns>The JSON file and the binary buffer; the buffer is empty, and the JSON file names none, when the
    /// scene has no triangles.</returns>
    public static (byte[] Json, byte[] Buffer) Write(ModelScene scene, string bufferUri, string textureFolder)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(bufferUri);
        ArgumentNullException.ThrowIfNull(textureFolder);

        var buffer = new MemoryStream();
        var views = new List<(int Offset, int Length, int Target)>();
        var accessors = new List<Action<Utf8JsonWriter>>();

        int AddView(ReadOnlySpan<byte> bytes, int target)
        {
            while (buffer.Length % 4 != 0)
            {
                buffer.WriteByte(0);
            }

            views.Add(((int)buffer.Length, bytes.Length, target));
            buffer.Write(bytes);
            return views.Count - 1;
        }

        int AddAccessor(Action<Utf8JsonWriter> write)
        {
            accessors.Add(write);
            return accessors.Count - 1;
        }

        // Accessor indexes per node and primitive.
        var primitiveAccessors = new List<GltfPrimitiveAccessors>[scene.Nodes.Count];
        for (int n = 0; n < scene.Nodes.Count; ++n)
        {
            primitiveAccessors[n] = [];
            foreach (ModelPrimitive primitive in scene.Nodes[n].Primitives)
            {
                IReadOnlyList<ModelVertex> vertices = primitive.Vertices;
                int count = vertices.Count;
                var positions = new byte[12 * count];
                var normals = new byte[12 * count];
                var colors = new byte[4 * count];
                var min = new Vector3(float.MaxValue);
                var max = new Vector3(float.MinValue);
                for (int i = 0; i < count; ++i)
                {
                    ModelVertex v = vertices[i];
                    WriteVector(positions.AsSpan(12 * i), v.Position);
                    WriteVector(normals.AsSpan(12 * i), v.Normal);
                    BinaryPrimitives.WriteUInt32LittleEndian(colors.AsSpan(4 * i), v.Color);
                    min = Vector3.Min(min, v.Position);
                    max = Vector3.Max(max, v.Position);
                }

                int position = AddAccessor(Accessor(AddView(positions, ArrayBuffer), Float, count, "VEC3", min, max));
                int normal = AddAccessor(Accessor(AddView(normals, ArrayBuffer), Float, count, "VEC3"));
                int color = AddAccessor(
                    Accessor(AddView(colors, ArrayBuffer), UnsignedByte, count, "VEC4", normalized: true));
                int? uv = null;
                if (scene.Materials[primitive.Material].Texture is not null)
                {
                    var uvs = new byte[8 * count];
                    for (int i = 0; i < count; ++i)
                    {
                        BinaryPrimitives.WriteSingleLittleEndian(uvs.AsSpan(8 * i), vertices[i].Uv.X);
                        BinaryPrimitives.WriteSingleLittleEndian(uvs.AsSpan((8 * i) + 4), vertices[i].Uv.Y);
                    }

                    uv = AddAccessor(Accessor(AddView(uvs, ArrayBuffer), Float, count, "VEC2"));
                }

                bool wide = count > ushort.MaxValue;
                IReadOnlyList<int> indices = primitive.Indices;
                var indexBytes = new byte[(wide ? 4 : 2) * indices.Count];
                for (int i = 0; i < indices.Count; ++i)
                {
                    if (wide)
                    {
                        BinaryPrimitives.WriteUInt32LittleEndian(indexBytes.AsSpan(4 * i), (uint)indices[i]);
                    }
                    else
                    {
                        BinaryPrimitives.WriteUInt16LittleEndian(indexBytes.AsSpan(2 * i), (ushort)indices[i]);
                    }
                }

                int index = AddAccessor(Accessor(
                    AddView(indexBytes, ElementArrayBuffer),
                    wide ? UnsignedInt : UnsignedShort,
                    indices.Count,
                    "SCALAR"));
                primitiveAccessors[n].Add(new GltfPrimitiveAccessors(position, normal, color, uv, index));
            }
        }

        while (buffer.Length % 4 != 0)
        {
            buffer.WriteByte(0);
        }

        using var json = new MemoryStream();
        using (var writer = new Utf8JsonWriter(json, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteStartObject("asset");
            writer.WriteString("version", "2.0");
            writer.WriteString("generator", "OpenSquadron Tools");
            writer.WriteEndObject();

            if (scene.Materials.Any(m => m.Unlit))
            {
                writer.WriteStartArray("extensionsUsed");
                writer.WriteStringValue(UnlitExtension);
                writer.WriteEndArray();
            }

            writer.WriteNumber("scene", 0);
            writer.WriteStartArray("scenes");
            writer.WriteStartObject();
            writer.WriteString("name", scene.Name);
            writer.WriteStartArray("nodes");
            for (int n = 0; n < scene.Nodes.Count; ++n)
            {
                if (scene.Nodes[n].Parent < 0)
                {
                    writer.WriteNumberValue(n);
                }
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WriteEndArray();

            WriteNodes(writer, scene, primitiveAccessors);
            WriteMeshes(writer, scene, primitiveAccessors);
            WriteMaterials(writer, scene);
            WriteTextures(writer, scene, textureFolder);

            if (views.Count == 0)
            {
                writer.WriteEndObject();
                writer.Flush();
                return (json.ToArray(), []);
            }

            writer.WriteStartArray("accessors");
            foreach (Action<Utf8JsonWriter> accessor in accessors)
            {
                accessor(writer);
            }

            writer.WriteEndArray();

            writer.WriteStartArray("bufferViews");
            foreach ((int offset, int length, int target) in views)
            {
                writer.WriteStartObject();
                writer.WriteNumber("buffer", 0);
                writer.WriteNumber("byteOffset", offset);
                writer.WriteNumber("byteLength", length);
                writer.WriteNumber("target", target);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();

            writer.WriteStartArray("buffers");
            writer.WriteStartObject();
            writer.WriteString("uri", bufferUri);
            writer.WriteNumber("byteLength", buffer.Length);
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return (json.ToArray(), buffer.ToArray());
    }

    private static void WriteNodes(
        Utf8JsonWriter writer,
        ModelScene scene,
        List<GltfPrimitiveAccessors>[] primitives)
    {
        var children = new List<int>[scene.Nodes.Count];
        for (int n = 0; n < scene.Nodes.Count; ++n)
        {
            children[n] = [];
            if (scene.Nodes[n].Parent >= 0)
            {
                children[scene.Nodes[n].Parent].Add(n);
            }
        }

        int mesh = 0;
        writer.WriteStartArray("nodes");
        for (int n = 0; n < scene.Nodes.Count; ++n)
        {
            ModelNode node = scene.Nodes[n];
            writer.WriteStartObject();
            writer.WriteString("name", node.Name);
            if (node.Translation != Vector3.Zero)
            {
                WriteArray(writer, "translation", node.Translation.X, node.Translation.Y, node.Translation.Z);
            }

            if (node.Rotation != Quaternion.Identity)
            {
                WriteArray(writer, "rotation", node.Rotation.X, node.Rotation.Y, node.Rotation.Z, node.Rotation.W);
            }

            if (node.Scale != Vector3.One)
            {
                WriteArray(writer, "scale", node.Scale.X, node.Scale.Y, node.Scale.Z);
            }

            if (primitives[n].Count > 0)
            {
                writer.WriteNumber("mesh", mesh++);
            }

            if (children[n].Count > 0)
            {
                writer.WriteStartArray("children");
                foreach (int child in children[n])
                {
                    writer.WriteNumberValue(child);
                }

                writer.WriteEndArray();
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteMeshes(
        Utf8JsonWriter writer,
        ModelScene scene,
        List<GltfPrimitiveAccessors>[] primitives)
    {
        if (primitives.All(p => p.Count == 0))
        {
            return;
        }

        writer.WriteStartArray("meshes");
        for (int n = 0; n < scene.Nodes.Count; ++n)
        {
            if (primitives[n].Count == 0)
            {
                continue;
            }

            writer.WriteStartObject();
            writer.WriteString("name", scene.Nodes[n].Name);
            writer.WriteStartArray("primitives");
            for (int p = 0; p < primitives[n].Count; ++p)
            {
                (int position, int normal, int color, int? uv, int indices) = primitives[n][p];
                writer.WriteStartObject();
                writer.WriteStartObject("attributes");
                writer.WriteNumber("POSITION", position);
                writer.WriteNumber("NORMAL", normal);
                writer.WriteNumber("COLOR_0", color);
                if (uv is int texcoord)
                {
                    writer.WriteNumber("TEXCOORD_0", texcoord);
                }

                writer.WriteEndObject();
                writer.WriteNumber("indices", indices);
                writer.WriteNumber("material", scene.Nodes[n].Primitives[p].Material);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteMaterials(Utf8JsonWriter writer, ModelScene scene)
    {
        if (scene.Materials.Count == 0)
        {
            return;
        }

        writer.WriteStartArray("materials");
        foreach (ModelMaterial material in scene.Materials)
        {
            writer.WriteStartObject();
            writer.WriteString("name", material.Name);
            writer.WriteStartObject("pbrMetallicRoughness");
            if (material.Texture is int texture)
            {
                writer.WriteStartObject("baseColorTexture");
                writer.WriteNumber("index", texture);
                writer.WriteEndObject();
            }

            writer.WriteNumber("metallicFactor", 0);
            writer.WriteNumber("roughnessFactor", 1);
            writer.WriteEndObject();
            if (material.AlphaMode != ModelAlphaMode.Opaque)
            {
                writer.WriteString("alphaMode", material.AlphaMode == ModelAlphaMode.Blend ? "BLEND" : "MASK");
            }

            if (material.DoubleSided)
            {
                writer.WriteBoolean("doubleSided", true);
            }

            if (material.Unlit)
            {
                writer.WriteStartObject("extensions");
                writer.WriteStartObject(UnlitExtension);
                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteTextures(Utf8JsonWriter writer, ModelScene scene, string textureFolder)
    {
        if (scene.Textures.Count == 0)
        {
            return;
        }

        var samplers = scene.Textures.Select(t => (t.RepeatU, t.RepeatV)).Distinct().ToList();
        writer.WriteStartArray("textures");
        for (int t = 0; t < scene.Textures.Count; ++t)
        {
            writer.WriteStartObject();
            writer.WriteNumber("sampler", samplers.IndexOf((scene.Textures[t].RepeatU, scene.Textures[t].RepeatV)));
            writer.WriteNumber("source", t);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();

        writer.WriteStartArray("images");
        foreach (ModelTexture texture in scene.Textures)
        {
            writer.WriteStartObject();
            writer.WriteString(
                "uri", textureFolder.Length == 0 ? texture.FileName : $"{textureFolder}/{texture.FileName}");
            writer.WriteEndObject();
        }

        writer.WriteEndArray();

        writer.WriteStartArray("samplers");
        foreach ((bool repeatU, bool repeatV) in samplers)
        {
            writer.WriteStartObject();
            writer.WriteNumber("magFilter", Linear);
            writer.WriteNumber("minFilter", Linear);
            writer.WriteNumber("wrapS", repeatU ? Repeat : ClampToEdge);
            writer.WriteNumber("wrapT", repeatV ? Repeat : ClampToEdge);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static Action<Utf8JsonWriter> Accessor(
        int view,
        int componentType,
        int count,
        string type,
        Vector3? min = null,
        Vector3? max = null,
        bool normalized = false) => writer =>
        {
            writer.WriteStartObject();
            writer.WriteNumber("bufferView", view);
            writer.WriteNumber("componentType", componentType);
            if (normalized)
            {
                writer.WriteBoolean("normalized", true);
            }

            writer.WriteNumber("count", count);
            writer.WriteString("type", type);
            if (min is Vector3 low && max is Vector3 high)
            {
                WriteArray(writer, "min", low.X, low.Y, low.Z);
                WriteArray(writer, "max", high.X, high.Y, high.Z);
            }

            writer.WriteEndObject();
        };

    private static void WriteArray(Utf8JsonWriter writer, string name, params ReadOnlySpan<float> values)
    {
        writer.WriteStartArray(name);
        foreach (float value in values)
        {
            writer.WriteNumberValue(value);
        }

        writer.WriteEndArray();
    }

    private static void WriteVector(Span<byte> target, Vector3 value)
    {
        BinaryPrimitives.WriteSingleLittleEndian(target, value.X);
        BinaryPrimitives.WriteSingleLittleEndian(target[4..], value.Y);
        BinaryPrimitives.WriteSingleLittleEndian(target[8..], value.Z);
    }
}
