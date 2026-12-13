using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// Converts a bundle to a folder and back: each file under its path and a manifest, <see cref="ManifestFileName"/>,
/// with everything the files do not show (header values, order, data offsets, the bytes after each name).
/// </summary>
public static class BundleFolder
{
    /// <summary>
    /// Name of the manifest file in the folder root.
    /// </summary>
    public const string ManifestFileName = "bundle.json";

    /// <summary><c>hashMode</c> of a bundle packed without a manifest, as in the original files.</summary>
    public const byte DefaultHashMode = 0x0C;

    /// <summary>Slot count of a bundle packed without a manifest, as in the original files.</summary>
    public const int DefaultSlotCount = 0x8000;

    /// <summary>Name key of a bundle packed without a manifest, as in the original files.</summary>
    public const byte DefaultXorKey = 0xAA;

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
    /// <exception cref="NotSupportedException">
    /// The data overlaps, has gaps or does not end at the end of <c>BNDT</c>: <see cref="Pack"/> could not write the
    /// same bytes back.
    /// </exception>
    public static void Unpack(BundleArchive bundle, string folder)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            throw new IOException($"Output folder '{folder}' is not empty.");
        }

        if (!bundle.HasContiguousData())
        {
            throw new NotSupportedException(
                "The file data overlaps, has gaps or does not fill BNDT; pack could not write the same bytes back.");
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
    /// Reads a bundle from <paramref name="folder"/>, ready for <see cref="BundleArchive.Write"/>.
    /// </summary>
    /// <param name="folder">A folder written by <see cref="Unpack"/>, or any folder of files.</param>
    /// <returns>The bundle.</returns>
    /// <remarks>
    /// With a manifest, the manifest decides which entries exist, their order and the order of their data; a file it
    /// lists must exist, a file it does not list is ignored. Without one, every file becomes the entry
    /// <c>\PATH\NAME</c> in upper case, with the header values of the original files (<see cref="DefaultHashMode"/>,
    /// <see cref="DefaultSlotCount"/> slots, key <see cref="DefaultXorKey"/>), entries sorted by hash slot and data in
    /// entry order.
    /// </remarks>
    /// <exception cref="IOException">
    /// A file listed in the manifest is missing, or two names give the same path ignoring case.
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// The manifest is not a version 1 bundle manifest, a <c>nameTail</c> is not hex, or a name is not a relative path.
    /// </exception>
    /// <exception cref="JsonException">The manifest is not valid JSON.</exception>
    public static BundleArchive Pack(string folder)
    {
        string manifestPath = Path.Combine(folder, ManifestFileName);
        return File.Exists(manifestPath) ? PackWithManifest(folder, manifestPath) : PackWithoutManifest(folder);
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

    private static BundleArchive PackWithManifest(string folder, string manifestPath)
    {
        BundleManifest manifest =
            JsonSerializer.Deserialize<BundleManifest>(File.ReadAllText(manifestPath), JsonOptions)
            ?? throw new InvalidDataException($"'{manifestPath}' is empty.");
        if (manifest.Format != "bundle" || manifest.Version != 1)
        {
            throw new InvalidDataException($"'{manifestPath}' is not a version 1 bundle manifest.");
        }

        var bundle = new BundleArchive
        {
            Kind = manifest.Kind,
            HashMode = manifest.HashMode,
            SlotCount = manifest.SlotCount,
            XorKey = manifest.XorKey,
            Reserved01 = manifest.Reserved01 ?? new byte[BundleArchive.Reserved01Size],
            Reserved0F = manifest.Reserved0F ?? new byte[BundleArchive.Reserved0FSize],
            HashTable = manifest.HashTable ?? [],
        };
        foreach (BundleManifestEntry item in manifest.Entries)
        {
            var entry = new BundleEntry
            {
                Name = item.Name,
                DataOffset = item.DataOffset,
                DataLength = item.DataLength ?? 0,
                NameTail = ParseHex(item.NameTail, item.Name),
                ReservedD0 = item.ReservedD0 ?? new byte[BundleEntry.ReservedD0Size],
            };
            if (manifest.Kind == BundleKind.Data)
            {
                string path = Path.Combine(folder, ToRelativePath(item.Name));
                if (!File.Exists(path))
                {
                    throw new IOException($"'{path}' is listed in {ManifestFileName} but missing.");
                }

                entry.Data = File.ReadAllBytes(path);
            }

            bundle.Entries.Add(entry);
        }

        _ = MapPaths(bundle.Entries);
        return bundle;
    }

    private static byte[] ParseHex(string? hex, string name)
    {
        try
        {
            return hex is null ? [] : Convert.FromHexString(hex);
        }
        catch (FormatException)
        {
            throw new InvalidDataException($"nameTail of '{name}' in {ManifestFileName} is not hex.");
        }
    }

    private static BundleArchive PackWithoutManifest(string folder)
    {
        var bundle = new BundleArchive
        {
            Kind = BundleKind.Data,
            HashMode = DefaultHashMode,
            SlotCount = DefaultSlotCount,
            XorKey = DefaultXorKey,
        };
        IEnumerable<string> files =
            Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal);
        foreach (string path in files)
        {
            string relative = Path.GetRelativePath(folder, path);
            bundle.Entries.Add(new BundleEntry
            {
                Name = @"\" + relative.Replace(Path.DirectorySeparatorChar, '\\').ToUpperInvariant(),
                Data = File.ReadAllBytes(path),
            });
        }

        _ = MapPaths(bundle.Entries);
        List<BundleEntry> sorted =
        [
            .. bundle.Entries.OrderBy(e =>
                BundleHash.Slot(BundleHash.Compute(e.Name, DefaultHashMode), DefaultSlotCount)),
        ];
        bundle.Entries.Clear();
        bundle.Entries.AddRange(sorted);
        for (int i = 0; i < sorted.Count; i++)
        {
            sorted[i].DataOffset = i;
        }

        return bundle;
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
