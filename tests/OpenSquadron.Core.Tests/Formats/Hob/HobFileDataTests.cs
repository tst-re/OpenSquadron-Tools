using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Formats.Hmt;
using OpenSquadron.Core.Formats.Hob;

namespace OpenSquadron.Core.Tests.Formats.Hob;

/// <summary>
/// Data level: every HMT and HOB file of the player's <c>DATA.DAT</c> (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class HobFileDataTests
{
    internal const string HmtSuffix = "_HMT";
    internal const string HobSuffix = "_HOB";

    /// <summary>
    /// Every file of the archive by its path, for example <c>data/level/lv_1/opkg_HOB</c>.
    /// </summary>
    internal static Dictionary<string, byte[]> LoadFiles()
    {
        string folder = GameData.GetPath("DATA", "OUT");
        List<DatPackage> packages = DatArchive.Read(
            File.ReadAllBytes(Path.Combine(folder, "DATA.HDR")), File.ReadAllBytes(Path.Combine(folder, "DATA.DAT")));
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (DatPackage package in packages)
        {
            Add(files, package.Name, package.Entries);
        }

        return files;
    }

    private static void Add(Dictionary<string, byte[]> files, string path, List<DatNode> nodes)
    {
        foreach (DatNode node in nodes)
        {
            string name = $"{path}/{node.Name}";
            if (node.IsDirectory)
            {
                Add(files, name, node.Children);
            }
            else if (node.Data != null)
            {
                files[name] = node.Data;
            }
        }
    }

    [Fact]
    public void Every_model_is_read_and_its_textures_decode()
    {
        Dictionary<string, byte[]> files = LoadFiles();
        int hmtCount = 0;
        int hobCount = 0;
        int objectCount = 0;
        IEnumerable<KeyValuePair<string, byte[]>> hmtFiles =
            files.Where(f => f.Key.EndsWith(HmtSuffix, StringComparison.Ordinal));
        foreach ((string path, byte[] hmtBytes) in hmtFiles)
        {
            HmtFile hmt = HmtFile.Read(hmtBytes, path);
            ++hmtCount;
            foreach (HmtTexture texture in hmt.Textures.OfType<HmtTexture>())
            {
                Assert.Equal(4 * texture.Width * texture.Height, texture.DecodeRgba().Length);
            }

            string hobPath = path[..^HmtSuffix.Length] + HobSuffix;
            if (hmt.Materials.Count == 0 || !files.TryGetValue(hobPath, out byte[]? hobBytes))
            {
                // The engine does not read the HOB file of a model without materials.
                continue;
            }

            HobFile hob = HobFile.Read(hobBytes, hmt.Materials.Count, hobPath);
            ++hobCount;
            foreach (HobObject obj in hob.Objects)
            {
                ++objectCount;

                // Part i is the i-th scene node in depth-first order.
                Assert.Equal(Enumerable.Range(0, obj.Parts.Count), obj.Parts.Select(p => p.NodeIndex));
                Assert.Equal(obj.Parts.Count, obj.Nodes.Count);
                Assert.NotNull(obj.LodTables[0]);
                Assert.Equal(obj.Parts.Count, obj.LodTables[0]!.Groups.Count);
            }
        }

        Assert.True(hmtCount > 0, "No HMT file found.");
        Assert.True(hobCount > 0, "No HOB file found.");
        Assert.True(objectCount >= hobCount);
        Assert.Equal(
            files.Keys.Count(k => k.EndsWith(HobSuffix, StringComparison.Ordinal)) - hobCount,
            files.Keys.Count(k => k.EndsWith(HobSuffix, StringComparison.Ordinal) &&
                                  HmtFile.Read(files[k[..^HobSuffix.Length] + HmtSuffix], k).Materials.Count == 0));
    }
}
