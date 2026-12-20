using OpenSquadron.Core.Export;
using OpenSquadron.Core.Formats.Hmt;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Imaging;
using OpenSquadron.Core.Tests.Formats.Hob;

namespace OpenSquadron.Core.Tests.Export;

/// <summary>
/// Data level: every model of the player's <c>DATA.DAT</c> (see <see cref="GameData"/>) exports at every level of
/// detail it has, to glTF that <see cref="GltfCheck"/> accepts and to OBJ, with its textures as PNG.
/// </summary>
[Trait("Category", "Data")]
public class ModelExportDataTests
{
    [Fact]
    public void Every_model_exports_at_every_level()
    {
        Dictionary<string, byte[]> files = HobFileDataTests.LoadFiles();
        int scenes = 0;
        int triangles = 0;
        var images = new HashSet<ModelTexture>();
        IEnumerable<KeyValuePair<string, byte[]>> hobFiles =
            files.Where(f => f.Key.EndsWith(HobFileDataTests.HobSuffix, StringComparison.Ordinal));
        foreach ((string path, byte[] hobBytes) in hobFiles)
        {
            string stem = path[..^HobFileDataTests.HobSuffix.Length];
            HmtFile hmt = HmtFile.Read(files[stem + HobFileDataTests.HmtSuffix], stem);
            if (hmt.Materials.Count == 0)
            {
                continue;
            }

            var builder = new ModelSceneBuilder(hmt);
            foreach (HobObject hob in HobFile.Read(hobBytes, hmt.Materials.Count, path).Objects)
            {
                for (int lod = 0; lod < hob.LodTables.Count; ++lod)
                {
                    if (builder.Build(hob, lod) is not ModelScene scene)
                    {
                        Assert.True(lod > 0, $"{stem}/{hob.Name}: no scene at level 0.");
                        continue;
                    }

                    ++scenes;
                    triangles += scene.Nodes.SelectMany(n => n.Primitives).Sum(p => p.Indices.Count / 3);
                    (byte[] json, byte[] buffer) = GltfWriter.Write(scene, "model.bin", "textures");
                    GltfCheck.Validate(json, buffer);
                    (string obj, string mtl) = ObjWriter.Write(scene, "model.mtl", "textures");
                    Assert.NotEmpty(obj);
                    Assert.NotEmpty(mtl);
                    images.UnionWith(scene.Textures);
                }
            }
        }

        foreach (ModelTexture texture in images)
        {
            Assert.True(PngWriter.Write(texture.Image).Length > 8);
        }

        Assert.True(scenes > 0, "No model found.");
        Assert.True(triangles > 0);
    }
}
