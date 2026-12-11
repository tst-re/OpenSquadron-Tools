using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// Converts packages to a folder tree and back. The folder holds one subfolder per package and a manifest,
/// <see cref="ManifestFileName"/>, with everything the files do not show (order, flags, reserved fields, gaps).
/// </summary>
public static class DatFolder
{
    /// <summary>
    /// Name of the manifest file in the folder root.
    /// </summary>
    public const string ManifestFileName = "dat-hdr.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Writes the packages to <paramref name="folder"/>, which must be empty or missing.
    /// </summary>
    /// <param name="packages">The packages to write.</param>
    /// <param name="folder">The output folder.</param>
    /// <exception cref="IOException">The folder is not empty, or two names differ only in case.</exception>
    public static void Unpack(IReadOnlyList<DatPackage> packages, string folder)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            throw new IOException($"Output folder '{folder}' is not empty.");
        }

        Directory.CreateDirectory(folder);
        CheckUniqueNames(packages.Select(p => p.Name), "package list");
        var manifest = new DatManifest();
        foreach (DatPackage package in packages)
        {
            string packageFolder = Path.Combine(folder, package.Name);
            Directory.CreateDirectory(packageFolder);
            manifest.Packages.Add(new DatManifestPackage
            {
                Name = package.Name,
                Reserved = package.Reserved.Any(r => r != 0) ? package.Reserved : null,
                DirectorySizeBit31 = package.DirectorySizeBit31 ? true : null,
                HeaderPad = package.HeaderPad.Any(b => b != 0) ? package.HeaderPad : null,
                Entries = UnpackLevel(package.Entries, packageFolder),
            });
        }

        File.WriteAllText(Path.Combine(folder, ManifestFileName), JsonSerializer.Serialize(manifest, JsonOptions));
    }

    /// <summary>
    /// Reads packages from <paramref name="folder"/>.
    /// </summary>
    /// <param name="folder">A folder written by <see cref="Unpack"/>, or a folder with one subfolder per package.</param>
    /// <returns>The packages, ready for <see cref="DatArchive.Write"/>.</returns>
    /// <remarks>
    /// With a manifest, the manifest decides which entries exist and in which order; a file listed there must exist.
    /// Without one, packages and entries are taken in ordinal name order, files get flag
    /// <see cref="DatEntryAttributes.Unknown02"/> as in the original data.
    /// </remarks>
    public static List<DatPackage> Pack(string folder)
    {
        string manifestPath = Path.Combine(folder, ManifestFileName);
        if (!File.Exists(manifestPath))
        {
            return PackWithoutManifest(folder);
        }

        DatManifest manifest = JsonSerializer.Deserialize<DatManifest>(File.ReadAllText(manifestPath), JsonOptions)
            ?? throw new InvalidDataException($"'{manifestPath}' is empty.");
        var packages = new List<DatPackage>();
        foreach (DatManifestPackage entry in manifest.Packages)
        {
            var package = new DatPackage
            {
                Name = entry.Name,
                Reserved = entry.Reserved ?? new int[3],
                DirectorySizeBit31 = entry.DirectorySizeBit31 ?? false,
                HeaderPad = entry.HeaderPad ?? new byte[8],
            };
            package.Entries.AddRange(PackLevel(entry.Entries, Path.Combine(folder, entry.Name)));
            packages.Add(package);
        }

        return packages;
    }

    private static List<DatManifestEntry> UnpackLevel(List<DatNode> nodes, string folder)
    {
        CheckUniqueNames(nodes.Select(n => n.Name), folder);
        var entries = new List<DatManifestEntry>();
        foreach (DatNode node in nodes)
        {
            string path = Path.Combine(folder, node.Name);
            var entry = new DatManifestEntry
            {
                Name = node.Name,
                Flags = (int)node.Flags,
                ReservedD = node.ReservedD != 0 ? node.ReservedD : null,
                UncompressedSize = node.UncompressedSize != -1 ? node.UncompressedSize : null,
                DataSizeField = node.DataSizeField,
                PadBefore = node.PadBefore,
                PadEnd = node.PadEnd,
            };
            if (node.IsDirectory)
            {
                Directory.CreateDirectory(path);
                entry.Children = UnpackLevel(node.Children, path);
            }
            else
            {
                File.WriteAllBytes(path, node.Data ?? []);
            }

            entries.Add(entry);
        }

        return entries;
    }

    private static IEnumerable<DatNode> PackLevel(List<DatManifestEntry> entries, string folder)
    {
        foreach (DatManifestEntry entry in entries)
        {
            string path = Path.Combine(folder, entry.Name);
            var node = new DatNode
            {
                Name = entry.Name,
                Flags = (DatEntryAttributes)entry.Flags,
                ReservedD = entry.ReservedD ?? 0,
                UncompressedSize = entry.UncompressedSize ?? -1,
                DataSizeField = entry.DataSizeField,
                PadBefore = entry.PadBefore,
                PadEnd = entry.PadEnd,
            };
            if (node.IsDirectory)
            {
                node.Children.AddRange(PackLevel(entry.Children ?? [], path));
            }
            else
            {
                node.Data = File.ReadAllBytes(path);
            }

            yield return node;
        }
    }

    private static List<DatPackage> PackWithoutManifest(string folder)
    {
        var packages = new List<DatPackage>();
        foreach (string packageFolder in Directory.GetDirectories(folder).Order(StringComparer.Ordinal))
        {
            var package = new DatPackage { Name = Path.GetFileName(packageFolder) };
            package.Entries.AddRange(ScanLevel(packageFolder));
            packages.Add(package);
        }

        return packages;
    }

    private static IEnumerable<DatNode> ScanLevel(string folder)
    {
        foreach (string path in Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal))
        {
            if (Directory.Exists(path))
            {
                var node = new DatNode { Name = Path.GetFileName(path), Flags = DatEntryAttributes.Directory };
                node.Children.AddRange(ScanLevel(path));
                yield return node;
            }
            else
            {
                yield return new DatNode
                {
                    Name = Path.GetFileName(path),
                    Flags = DatEntryAttributes.Unknown02,
                    Data = File.ReadAllBytes(path),
                };
            }
        }
    }

    private static void CheckUniqueNames(IEnumerable<string> names, string where)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in names)
        {
            if (!seen.Add(name))
            {
                throw new IOException($"Two entries named '{name}' (ignoring case) in {where}.");
            }
        }
    }
}
