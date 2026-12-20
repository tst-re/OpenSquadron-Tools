using System.CommandLine;
using System.Text;
using OpenSquadron.Core.Export;
using OpenSquadron.Core.Formats.Hmt;
using OpenSquadron.Core.Formats.Hob;
using OpenSquadron.Core.Imaging;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq model</c>: export the game's models to common 3D formats.
/// </summary>
internal static class ModelCommand
{
    /// <summary>
    /// The folder of the images, beside the model files.
    /// </summary>
    public const string TextureFolder = "textures";

    private const string Gltf = "gltf";
    private const string Obj = "obj";

    /// <summary>
    /// Creates the <c>model</c> command group.
    /// </summary>
    /// <param name="output">Receives the commands' normal output.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output)
    {
        var source = new Argument<string>("source")
        {
            Description = "The game folder, a folder unpacked by osq dat unpack, or one HOB file (name_HOB) with " +
                "its HMT file (name_HMT) beside it.",
        };
        var outFolder = new Argument<string>("out-folder") { Description = "Empty or missing output folder." };
        var format = new Option<string>("--format")
        {
            Description = "gltf: glTF 2.0 (.gltf, .bin and PNG images); obj: Wavefront OBJ with an MTL file.",
            DefaultValueFactory = _ => Gltf,
        };
        format.AcceptOnlyFromAmong(Gltf, Obj);
        var lod = new Option<int>("--lod")
        {
            Description = "Level of detail, 0 (the most detailed) to 3; objects without that level are skipped.",
            DefaultValueFactory = _ => 0,
        };
        lod.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<int>() is < 0 or > 3)
            {
                result.AddError("--lod must be 0, 1, 2 or 3.");
            }
        });
        var model = new Option<string>("--model")
        {
            Description = "Export only this model: its name (ship) or its path (data/crafts/ship).",
        };
        var export = new Command("export", "Write the models of <source> to <out-folder>, one file per object.")
        {
            source,
            outFolder,
            format,
            lod,
            model,
        };
        export.SetAction(result => Export(
            result.GetRequiredValue(source),
            result.GetRequiredValue(outFolder),
            result.GetValue(format) ?? Gltf,
            result.GetValue(lod),
            result.GetValue(model),
            output));

        return new Command("model", "Export the game's models (HOB and HMT files).") { export };
    }

    private static int Export(
        string sourcePath, string outFolder, string format, int lod, string? only, TextWriter output)
    {
        if (Directory.Exists(outFolder) && Directory.EnumerateFileSystemEntries(outFolder).Any())
        {
            throw new IOException($"Output folder '{outFolder}' is not empty.");
        }

        (List<ModelFiles> models, List<string> unpaired) = ModelSource.Open(sourcePath);
        if (only is not null)
        {
            string wanted = only.Replace('\\', '/').Trim('/');
            models = [.. models.Where(m => string.Equals(m.Path, wanted, StringComparison.OrdinalIgnoreCase) ||
                m.Path.EndsWith("/" + wanted, StringComparison.OrdinalIgnoreCase))];
            unpaired.Clear();
            if (models.Count == 0)
            {
                throw new IOException($"'{sourcePath}' has no model '{only}'.");
            }
        }

        foreach (string path in unpaired)
        {
            output.WriteLine($"{path}: skipped, no {Path.GetFileName(path)}{ModelSource.HmtSuffix} beside it.");
        }

        int exportedModels = 0;
        int exportedObjects = 0;
        foreach (ModelFiles files in models)
        {
            HmtFile hmt = HmtFile.Read(files.ReadHmt(), files.Path + ModelSource.HmtSuffix);
            if (hmt.Materials.Count == 0)
            {
                output.WriteLine($"{files.Path}: skipped, its HMT file has no materials (the game does not load it).");
                continue;
            }

            HobFile hob = HobFile.Read(files.ReadHob(), hmt.Materials.Count, files.Path + ModelSource.HobSuffix);
            string folder = Path.Combine([outFolder, .. files.Path.Split('/').Select(ModelSceneBuilder.SafeFileName)]);
            var builder = new ModelSceneBuilder(hmt);
            var stems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var images = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var skipped = new List<string>();
            int objects = 0;
            foreach (HobObject hobObject in hob.Objects)
            {
                ModelScene? scene = builder.Build(hobObject, lod);
                if (scene is null)
                {
                    skipped.Add(hobObject.Nodes.Count == 0
                        ? $"{hobObject.Name} (no scene nodes)"
                        : $"{hobObject.Name} (no LOD {lod})");
                    continue;
                }

                string stem = ModelSceneBuilder.SafeFileName(hobObject.Name);
                string unique = stem;
                for (int n = 2; !stems.Add(unique); ++n)
                {
                    unique = $"{stem}_{n}";
                }

                Directory.CreateDirectory(folder);
                WriteScene(scene, Path.Combine(folder, unique), format);
                foreach (ModelTexture texture in scene.Textures.Where(t => images.Add(t.FileName)))
                {
                    Directory.CreateDirectory(Path.Combine(folder, TextureFolder));
                    File.WriteAllBytes(
                        Path.Combine(folder, TextureFolder, texture.FileName), PngWriter.Write(texture.Image));
                }

                ++objects;
            }

            var line = new StringBuilder(
                $"{files.Path}: {Count(objects, "object")}, {Count(images.Count, "texture")}");
            if (skipped.Count > 0)
            {
                line.Append("; skipped ").AppendJoin(", ", skipped);
            }

            output.WriteLine(line.Append('.').ToString());
            if (objects > 0)
            {
                ++exportedModels;
                exportedObjects += objects;
            }
        }

        output.WriteLine(
            $"Exported {Count(exportedModels, "model")}, {Count(exportedObjects, "object")} to {outFolder}.");
        return Program.ExitSuccess;
    }

    private static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? "" : "s")}";

    private static void WriteScene(ModelScene scene, string stem, string format)
    {
        string name = Path.GetFileName(stem);
        if (format == Obj)
        {
            (string obj, string mtl) = ObjWriter.Write(scene, name + ".mtl", TextureFolder);
            File.WriteAllText(stem + ".obj", obj);
            File.WriteAllText(stem + ".mtl", mtl);
            return;
        }

        (byte[] json, byte[] buffer) = GltfWriter.Write(scene, name + ".bin", TextureFolder);
        File.WriteAllBytes(stem + ".gltf", json);
        if (buffer.Length > 0)
        {
            File.WriteAllBytes(stem + ".bin", buffer);
        }
    }
}
