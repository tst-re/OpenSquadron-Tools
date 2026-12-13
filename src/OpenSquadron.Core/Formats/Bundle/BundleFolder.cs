using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// Writes a bundle to a folder: each file under its path and a manifest, <see cref="ManifestFileName"/>, with
/// everything the files do not show (header values, order, data offsets, the bytes after each name).
/// </summary>
public static class BundleFolder
{
    /// <summary>
    /// Name of the manifest file in the folder root.
    /// </summary>
    public const string ManifestFileName = "bundle.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Writes the bundle to <paramref name="folder"/>, which must be empty or missing. A file named
    /// <c>\DIR\NAME.EXT</c> goes to <c>DIR\NAME.EXT</c> under the folder. A directory-only bundle has no data, so
    /// only the manifest is written.
    /// </summary>
    /// <param name="bundle">The bundle, from <see cref="BundleArchive.Read"/>.</param>
    /// <param name="folder">The output folder.</param>
    /// <exception cref="IOException">
    /// The folder is not empty, two names give the same path (ignoring case), a name is both a file and a folder, or a
    /// name is the manifest's.
    /// </exception>
    /// <exception cref="InvalidDataException">A name cannot be a relative file path.</exception>
    public static void Unpack(BundleArchive bundle, string folder)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            throw new IOException($"Output folder '{folder}' is not empty.");
        }

        List<string> paths = MapPaths(bundle.Entries);
        Directory.CreateDirectory(folder);
        if (bundle.Kind == BundleKind.Data)
        {
            for (int i = 0; i < bundle.Entries.Count; i++)
            {
                string path = Path.Combine(folder, paths[i]);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, bundle.Entries[i].Data ?? []);
            }
        }

        File.WriteAllText(
            Path.Combine(folder, ManifestFileName), JsonSerializer.Serialize(CreateManifest(bundle), JsonOptions));
    }

    /// <summary>
    /// Gets the relative file path of an entry name: the name without its leading <c>\</c>, with the system's
    /// separator.
    /// </summary>
    /// <param name="name">The entry name, for example <c>\DIR\NAME.EXT</c>.</param>
    /// <returns>The relative path, for example <c>DIR\NAME.EXT</c>.</returns>
    /// <exception cref="InvalidDataException">
    /// The name has a drive, an empty, <c>.</c> or <c>..</c> part, or a character not allowed in file names.
    /// </exception>
    public static string ToRelativePath(string name)
    {
        string[] parts = (name.StartsWith('\\') ? name[1..] : name).Split('\\');
        foreach (string part in parts)
        {
            if (part.Length == 0 || part is "." or ".." || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || part.Contains(':', StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Entry name '{name}' is not a relative file path.");
            }
        }

        return Path.Combine(parts);
    }

    private static List<string> MapPaths(List<BundleEntry> entries)
    {
        var paths = new List<string>(entries.Count);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (BundleEntry entry in entries)
        {
            string path = ToRelativePath(entry.Name);
            if (path.Equals(ManifestFileName, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException($"Entry '{entry.Name}' has the name of the manifest, {ManifestFileName}.");
            }

            if (!files.Add(path))
            {
                throw new IOException($"Two entries give the path '{path}' (ignoring case).");
            }

            for (string? parent = Path.GetDirectoryName(path); !string.IsNullOrEmpty(parent);
                parent = Path.GetDirectoryName(parent))
            {
                folders.Add(parent);
            }

            paths.Add(path);
        }

        string? clash = files.FirstOrDefault(folders.Contains);
        if (clash is not null)
        {
            throw new IOException($"'{clash}' is both a file and a folder.");
        }

        return paths;
    }

    private static BundleManifest CreateManifest(BundleArchive bundle)
    {
        var manifest = new BundleManifest
        {
            Kind = bundle.Kind,
            HashMode = bundle.HashMode,
            SlotCount = bundle.SlotCount,
            XorKey = bundle.XorKey,
            Reserved01 = bundle.Reserved01.Any(b => b != 0) ? bundle.Reserved01 : null,
            Reserved0F = bundle.Reserved0F.Any(b => b != 0) ? bundle.Reserved0F : null,
            HashTable = bundle.HashTable.AsSpan().SequenceEqual(bundle.BuildHashTable()) ? null : bundle.HashTable,
        };
        foreach (BundleEntry entry in bundle.Entries)
        {
            manifest.Entries.Add(new BundleManifestEntry
            {
                Name = entry.Name,
                DataOffset = entry.DataOffset,
                DataLength = bundle.Kind == BundleKind.DirectoryOnly ? entry.DataLength : null,
                NameTail = TrimmedHex(entry.NameTail),
                ReservedD0 = entry.ReservedD0.Any(b => b != 0) ? entry.ReservedD0 : null,
            });
        }

        return manifest;
    }

    private static string? TrimmedHex(byte[] bytes)
    {
        int length = Array.FindLastIndex(bytes, b => b != 0) + 1;
        return length == 0 ? null : Convert.ToHexString(bytes, 0, length);
    }
}
