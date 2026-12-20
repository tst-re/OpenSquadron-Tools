using System.Globalization;
using System.Numerics;
using System.Text;

namespace OpenSquadron.Core.Export;

/// <summary>
/// Writes a <see cref="ModelScene"/> as Wavefront OBJ with an MTL material library. OBJ has no node tree, so
/// the transforms are applied to the vertices and every node with triangles becomes an object (<c>o</c>). The
/// vertex colors are written as <c>v x y z r g b</c>, an extension that Blender and MeshLab read; their alpha
/// and the materials' alpha mode, unlit flag and double-sidedness are lost. V is flipped (<c>1 - v</c>),
/// because OBJ puts V = 0 at the bottom of the image.
/// </summary>
/// <seealso href="https://paulbourke.net/dataformats/obj/">OBJ format</seealso>
public static class ObjWriter
{
    /// <summary>
    /// Writes a scene.
    /// </summary>
    /// <param name="scene">The scene.</param>
    /// <param name="materialLibrary">The file name of the MTL file, as the OBJ file names it.</param>
    /// <param name="textureFolder">The folder of the images relative to the MTL file, for example
    /// <c>textures</c>.</param>
    /// <returns>The OBJ and MTL files, as text with <c>\n</c> line ends.</returns>
    public static (string Obj, string Mtl) Write(ModelScene scene, string materialLibrary, string textureFolder)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(materialLibrary);
        ArgumentNullException.ThrowIfNull(textureFolder);

        var world = new Matrix4x4[scene.Nodes.Count];
        for (int n = 0; n < scene.Nodes.Count; ++n)
        {
            ModelNode node = scene.Nodes[n];
            world[n] = node.Parent >= 0 ? node.ToMatrix() * world[node.Parent] : node.ToMatrix();
        }

        var obj = new StringBuilder();
        obj.Append("# ").Append(scene.Name).Append('\n');
        obj.Append("mtllib ").Append(materialLibrary).Append('\n');
        int vertexBase = 1;
        int uvBase = 1;
        for (int n = 0; n < scene.Nodes.Count; ++n)
        {
            ModelNode node = scene.Nodes[n];
            if (node.Primitives.Count == 0)
            {
                continue;
            }

            Matrix4x4 matrix = world[n];
            Matrix4x4 normalMatrix = Matrix4x4.Invert(matrix, out Matrix4x4 inverse)
                ? Matrix4x4.Transpose(inverse)
                : matrix;
            bool mirrored = matrix.GetDeterminant() < 0;
            obj.Append("o ").Append(Name(node.Name)).Append('\n');
            foreach (ModelPrimitive primitive in node.Primitives)
            {
                ModelMaterial material = scene.Materials[primitive.Material];
                bool textured = material.Texture is not null;
                foreach (ModelVertex vertex in primitive.Vertices)
                {
                    Vector3 p = Vector3.Transform(vertex.Position, matrix);
                    obj.Append("v ").Append(Number(p.X)).Append(' ').Append(Number(p.Y)).Append(' ').Append(Number(p.Z))
                        .Append(' ').Append(Number((vertex.Color & 0xFF) / 255f))
                        .Append(' ').Append(Number(((vertex.Color >> 8) & 0xFF) / 255f))
                        .Append(' ').Append(Number(((vertex.Color >> 16) & 0xFF) / 255f)).Append('\n');
                }

                foreach (ModelVertex vertex in primitive.Vertices)
                {
                    Vector3 normal = Vector3.TransformNormal(vertex.Normal, normalMatrix);
                    float length = normal.Length();
                    normal = length > 1e-12f ? normal / length : vertex.Normal;
                    obj.Append("vn ").Append(Number(normal.X)).Append(' ').Append(Number(normal.Y)).Append(' ')
                        .Append(Number(normal.Z)).Append('\n');
                }

                if (textured)
                {
                    foreach (ModelVertex vertex in primitive.Vertices)
                    {
                        obj.Append("vt ").Append(Number(vertex.Uv.X)).Append(' ').Append(Number(1f - vertex.Uv.Y))
                            .Append('\n');
                    }
                }

                obj.Append("usemtl ").Append(Name(material.Name)).Append('\n');
                IReadOnlyList<int> indices = primitive.Indices;
                for (int i = 0; i + 2 < indices.Count; i += 3)
                {
                    obj.Append('f');
                    foreach (int corner in mirrored ? [0, 2, 1] : (int[])[0, 1, 2])
                    {
                        int index = indices[i + corner];
                        int v = vertexBase + index;
                        obj.Append(' ').Append(v).Append('/');
                        if (textured)
                        {
                            obj.Append(uvBase + index);
                        }

                        obj.Append('/').Append(v);
                    }

                    obj.Append('\n');
                }

                vertexBase += primitive.Vertices.Count;
                if (textured)
                {
                    uvBase += primitive.Vertices.Count;
                }
            }
        }

        var mtl = new StringBuilder();
        mtl.Append("# ").Append(scene.Name).Append('\n');
        foreach (ModelMaterial material in scene.Materials)
        {
            mtl.Append('\n').Append("newmtl ").Append(Name(material.Name)).Append('\n');
            mtl.Append("Ka 1 1 1\nKd 1 1 1\nKs 0 0 0\n");
            mtl.Append("illum ").Append(material.Unlit ? '0' : '1').Append('\n');
            if (material.Texture is int texture)
            {
                string file = scene.Textures[texture].FileName;
                mtl.Append("map_Kd ").Append(textureFolder.Length == 0 ? file : $"{textureFolder}/{file}").Append('\n');
            }
        }

        return (obj.ToString(), mtl.ToString());
    }

    private static string Name(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (char c in name)
        {
            builder.Append(char.IsWhiteSpace(c) || char.IsControl(c) ? '_' : c);
        }

        return builder.Length == 0 ? "_" : builder.ToString();
    }

    private static string Number(float value) =>
        (value == 0f ? 0f : value).ToString("0.######", CultureInfo.InvariantCulture);
}
