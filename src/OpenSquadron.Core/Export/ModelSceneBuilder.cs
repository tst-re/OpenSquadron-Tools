using System.Numerics;
using System.Text;
using OpenSquadron.Core.Formats.Hmt;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Imaging;

namespace OpenSquadron.Core.Export;

/// <summary>
/// Builds the <see cref="ModelScene"/> of a HOB object with the materials and textures of its HMT file.
/// </summary>
/// <remarks>
/// <para>
/// The game's model space is right-handed with +Y down and the front towards +Z; the root node turns it by 180°
/// about Z into the space of <see cref="ModelScene"/> (+Y up, front +Z). It is a rotation, not a mirror. Below
/// the root the nodes and vertices keep the game's values.
/// </para>
/// <para>
/// Every scene node becomes a node with its transform; anchors become empty child nodes named
/// <c>anchor:&lt;name&gt;</c>. Hidden faces are left out; a quad becomes two triangles. The game's renderer
/// draws a triangle whose corners run counter-clockwise seen from the viewer (<c>D3DCULL_CW</c> on a screen
/// whose Y follows the game's Y), so the stored order is kept. The stored normals point to the back of the face
/// and are negated; unlit faces get the normal of their plane. Collision shapes are not exported.
/// </para>
/// <para>
/// One instance serves all objects of one HMT file and decodes each texture once.
/// </para>
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md#coordinates-and-units">HOB format: coordinates and units</seealso>
public sealed class ModelSceneBuilder
{
    /// <summary>
    /// Prefix of the names of the anchor nodes.
    /// </summary>
    public const string AnchorPrefix = "anchor:";

    private readonly HmtFile materials;
    private readonly Dictionary<int, ModelTexture> textures = [];
    private readonly HashSet<string> textureNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="ModelSceneBuilder"/> class.
    /// </summary>
    /// <param name="materials">The HMT file of the HOB file.</param>
    public ModelSceneBuilder(HmtFile materials)
    {
        ArgumentNullException.ThrowIfNull(materials);
        this.materials = materials;
    }

    /// <summary>
    /// Gets the rotation from the game's model space to the scene's: 180° about Z, <c>(x, y, z)</c> to
    /// <c>(-x, -y, z)</c>.
    /// </summary>
    public static Quaternion GameToScene { get; } = new(0, 0, 1, 0);

    /// <summary>
    /// Builds the scene of an object at one level of detail.
    /// </summary>
    /// <param name="hob">The object, read with the material count of this builder's HMT file.</param>
    /// <param name="lod">The level of detail, 0 to 3.</param>
    /// <returns>The scene; null when the object has no scene nodes or no table for <paramref name="lod"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lod"/> is not 0 to 3.</exception>
    public ModelScene? Build(HobObject hob, int lod)
    {
        ArgumentNullException.ThrowIfNull(hob);
        ArgumentOutOfRangeException.ThrowIfNegative(lod);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lod, hob.LodTables.Count);
        if (hob.Nodes.Count == 0 || hob.LodTables[lod] is not HobLodTable table)
        {
            return null;
        }

        var meshes = new List<HobMesh>[hob.Nodes.Count];
        for (int i = 0; i < meshes.Length; ++i)
        {
            meshes[i] = lod == 0 ? [.. hob.Nodes[i].Meshes] : [];
        }

        if (lod > 0)
        {
            for (int part = 0; part < table.Groups.Count && part < hob.Parts.Count; ++part)
            {
                meshes[hob.Parts[part].NodeIndex].AddRange(table.Groups[part]);
            }
        }

        var names = new string?[hob.Nodes.Count];
        foreach (HobPartName partName in hob.PartNames)
        {
            if (partName.PartIndex < hob.Parts.Count)
            {
                names[hob.Parts[partName.PartIndex].NodeIndex] ??= partName.Name;
            }
        }

        var scene = new ModelSceneState();
        var nodes = new List<ModelNode> { new() { Name = hob.Name, Parent = -1, Rotation = GameToScene } };
        for (int i = 0; i < hob.Nodes.Count; ++i)
        {
            HobNode node = hob.Nodes[i];
            HobNodeTransform transform = node.Transform;
            float[,] r = transform.RotationMatrix();
            Vector3 scale = (transform.Flags & HobNodeAttributes.Scale) != 0 ? transform.Scale : Vector3.One;
            Vector3 pivot = transform.Pivot * scale;
            Vector3 rotatedPivot = new(
                (r[0, 0] * pivot.X) + (r[0, 1] * pivot.Y) + (r[0, 2] * pivot.Z),
                (r[1, 0] * pivot.X) + (r[1, 1] * pivot.Y) + (r[1, 2] * pivot.Z),
                (r[2, 0] * pivot.X) + (r[2, 1] * pivot.Y) + (r[2, 2] * pivot.Z));
            nodes.Add(new ModelNode
            {
                Name = names[i] ?? $"node{i}",
                Parent = node.ParentIndex + 1,
                Translation = transform.Offset - rotatedPivot,
                Rotation = Rotation(transform),
                Scale = scale,
                Primitives = BuildPrimitives(meshes[i], scene),
            });
        }

        foreach (HobAnchor anchor in hob.Anchors)
        {
            if (anchor.PartIndex >= hob.Parts.Count)
            {
                continue;
            }

            for (int k = 0; k < anchor.Items.Count; ++k)
            {
                nodes.Add(new ModelNode
                {
                    Name = anchor.Items.Count == 1 ? AnchorPrefix + anchor.Name : $"{AnchorPrefix}{anchor.Name}:{k}",
                    Parent = hob.Parts[anchor.PartIndex].NodeIndex + 1,
                    Translation = anchor.Items[k].Position,
                });
            }
        }

        return new ModelScene
        {
            Name = hob.Name,
            Nodes = nodes,
            Materials = scene.Materials,
            Textures = scene.Textures,
        };
    }

    /// <summary>
    /// Makes a name safe as a file name and as a URI path element: letters, digits, <c>-</c>, <c>_</c> and
    /// <c>.</c> stay, any other character becomes <c>_</c>.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The safe name; <c>_</c> for an empty name.</returns>
    public static string SafeFileName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var builder = new StringBuilder(name.Length);
        foreach (char c in name)
        {
            builder.Append(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_');
        }

        string safe = builder.ToString().Trim('.');
        return safe.Length == 0 ? "_" : safe;
    }

    private static Quaternion Rotation(HobNodeTransform transform)
    {
        Quaternion q = transform.Rotation;
        return (transform.Flags & HobNodeAttributes.RotateQuaternion) == 0 || q.LengthSquared() == 0f
            ? Quaternion.Identity
            : Quaternion.Normalize(q);
    }

    private static Vector3 Unit(Vector3 v, Vector3 fallback)
    {
        float length = v.Length();
        return length > 1e-12f && float.IsFinite(length) ? v / length : fallback;
    }

    private List<ModelPrimitive> BuildPrimitives(List<HobMesh> meshes, ModelSceneState scene)
    {
        var primitives = new Dictionary<int, ModelPrimitiveBuilder>();
        var order = new List<int>();
        foreach (HobMesh mesh in meshes)
        {
            foreach (HobFace face in mesh.Faces)
            {
                if ((face.Flags & HobFaceAttributes.Hidden) != 0)
                {
                    continue;
                }

                int material = MaterialFor(face, scene);
                if (!primitives.TryGetValue(material, out ModelPrimitiveBuilder? primitive))
                {
                    primitive = new ModelPrimitiveBuilder();
                    primitives.Add(material, primitive);
                    order.Add(material);
                }

                AddFace(mesh, face, primitive);
            }
        }

        return [.. order.Select(m => primitives[m].ToPrimitive(m))];
    }

    private static void AddFace(HobMesh mesh, HobFace face, ModelPrimitiveBuilder primitive)
    {
        IReadOnlyList<HobCorner> corners = face.Corners;
        int count = corners.Count;
        var positions = new Vector3[count];
        for (int i = 0; i < count; ++i)
        {
            positions[i] = mesh.Positions[corners[i].VertexIndex].ToVector3();
        }

        // Triangles (0, 1, 2) and (0, 2, 3), as the renderer draws them.
        int[] triangles = count == 4 ? [0, 1, 2, 0, 2, 3] : [0, 1, 2];
        Vector3 plane = Vector3.Zero;
        for (int t = 0; t < triangles.Length; t += 3)
        {
            Vector3 a = positions[triangles[t]];
            plane += Vector3.Cross(positions[triangles[t + 1]] - a, positions[triangles[t + 2]] - a);
        }

        plane = Unit(plane, Vector3.UnitZ);
        bool lit = (face.Flags & HobFaceAttributes.Lit) != 0;
        bool uv = (face.Flags & HobFaceAttributes.Uv) != 0;
        var indices = new int[count];
        for (int i = 0; i < count; ++i)
        {
            HobCorner corner = corners[i];
            Vector3 normal = lit && corner.NormalIndex < mesh.Normals.Count
                ? Unit(-mesh.Normals[corner.NormalIndex].ToVector3(), plane)
                : plane;
            indices[i] = primitive.Add(new ModelVertex(
                positions[i],
                normal,
                ModelVertex.PackColor(corner.Color.R, corner.Color.G, corner.Color.B, corner.Color.A),
                uv ? new Vector2(corner.U / HobCorner.UvScale, corner.V / HobCorner.UvScale) : Vector2.Zero));
        }

        foreach (int t in triangles)
        {
            primitive.Indices.Add(indices[t]);
        }
    }

    private int MaterialFor(HobFace face, ModelSceneState scene)
    {
        bool unlit = (face.Flags & HobFaceAttributes.Lit) == 0;
        bool translucent = (face.Flags & HobFaceAttributes.Translucent) != 0;
        bool twoSided = (face.Flags & HobFaceAttributes.TwoSided) != 0;
        var key = (face.MaterialIndex, unlit, translucent, twoSided);
        if (scene.MaterialIndex.TryGetValue(key, out int index))
        {
            return index;
        }

        HmtMaterial source = materials.Materials[face.MaterialIndex];
        int? texture = null;
        bool transparent = false;
        if ((source.Flags & HmtMaterialAttributes.Textured) != 0 && source.TextureIndex is int textureIndex)
        {
            ModelTexture modelTexture = Texture(textureIndex);
            transparent = modelTexture.Image.HasTransparency();
            if (!scene.TextureIndex.TryGetValue(textureIndex, out int sceneTexture))
            {
                sceneTexture = scene.Textures.Count;
                scene.Textures.Add(modelTexture);
                scene.TextureIndex.Add(textureIndex, sceneTexture);
            }

            texture = sceneTexture;
        }

        string name = source.Name + (unlit ? "_unlit" : "") + (translucent ? "_blend" : "") + (twoSided ? "_2s" : "");
        index = scene.Materials.Count;
        scene.Materials.Add(new ModelMaterial
        {
            Name = name,
            Texture = texture,
            Unlit = unlit,
            AlphaMode = translucent ? ModelAlphaMode.Blend : transparent ? ModelAlphaMode.Mask : ModelAlphaMode.Opaque,
            DoubleSided = twoSided,
        });
        scene.MaterialIndex.Add(key, index);
        return index;
    }

    private ModelTexture Texture(int index)
    {
        if (textures.TryGetValue(index, out ModelTexture? texture))
        {
            return texture;
        }

        HmtTexture source = materials.Textures[index]
            ?? throw new InvalidOperationException($"Texture {index} is not used by any material.");
        string stem = SafeFileName(source.Name);
        string fileName = stem + ".png";
        for (int n = 2; !textureNames.Add(fileName); ++n)
        {
            fileName = $"{stem}_{n}.png";
        }

        texture = new ModelTexture
        {
            FileName = fileName,
            Image = new RgbaImage(source.Width, source.Height, source.DecodeRgba()),
            RepeatU = (source.Flags & HmtTextureAttributes.WrapU) != 0,
            RepeatV = (source.Flags & HmtTextureAttributes.WrapV) != 0,
        };
        textures.Add(index, texture);
        return texture;
    }
}
