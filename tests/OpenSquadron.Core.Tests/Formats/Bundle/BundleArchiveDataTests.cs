using System.Buffers.Binary;
using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

/// <summary>
/// Data level: every <c>BUNDLE.nnn</c> in the player's game folder and its <c>DATA</c> folder (see
/// <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class BundleArchiveDataTests
{
    [Fact]
    public void Every_bundle_reads_and_unpacks_to_its_data()
    {
        string[] files =
        [
            .. Directory.GetFiles(GameData.Folder, "BUNDLE.0??"),
            .. Directory.GetFiles(GameData.GetPath("DATA"), "BUNDLE.0??"),
        ];
        int bundles = 0;
        foreach (string file in files)
        {
            byte[] bytes = File.ReadAllBytes(file);
            if (!bytes.AsSpan().StartsWith("BUND"u8))
            {
                // The game skips such a file too ("Invalid Bundle file found").
                Assert.Throws<InvalidDataException>(() => BundleArchive.Read(bytes, file));
                continue;
            }

            BundleArchive bundle = BundleArchive.Read(bytes, file);
            Assert.NotEmpty(bundle.Entries);
            Assert.Equal(bundle.BuildHashTable(), bundle.HashTable);
            using var temp = new TempFolder();
            BundleFolder.Unpack(bundle, temp.Path);
            Assert.True(File.Exists(Path.Combine(temp.Path, BundleFolder.ManifestFileName)));
            if (bundle.Kind == BundleKind.Data)
            {
                long baseOffset = 24 + BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(12));
                foreach (BundleEntry entry in bundle.Entries)
                {
                    byte[] unpacked = File.ReadAllBytes(
                        Path.Combine(temp.Path, BundleFolder.ToRelativePath(entry.Name)));
                    Assert.True(
                        unpacked.AsSpan().SequenceEqual(
                            bytes.AsSpan((int)(baseOffset + entry.DataOffset), entry.DataLength)),
                        $"{file}: {entry.Name} differs from its data.");
                }
            }

            bundles++;
        }

        Assert.True(bundles > 0, "No bundle found in the game folder.");
    }
}
