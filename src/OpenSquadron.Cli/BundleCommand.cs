using System.CommandLine;
using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq bundle</c>: list, unpack and pack <c>BUNDLE.nnn</c> files.
/// </summary>
internal static class BundleCommand
{
    /// <summary>
    /// Creates the <c>bundle</c> command group.
    /// </summary>
    /// <param name="output">Receives the commands' normal output.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output)
    {
        var listFile = new Argument<string>("bundle-file") { Description = "A BUNDLE.nnn file." };
        var list = new Command("list", "List the files of a bundle with their sizes.") { listFile };
        list.SetAction(result => List(result.GetRequiredValue(listFile), output));

        var unpackFile = new Argument<string>("bundle-file") { Description = "A BUNDLE.nnn file." };
        var unpackOutput = new Argument<string>("out-folder") { Description = "Empty or missing output folder." };
        var unpack = new Command("unpack", "Unpack the files of a bundle into <out-folder>.")
        {
            unpackFile,
            unpackOutput,
        };
        unpack.SetAction(result =>
            Unpack(result.GetRequiredValue(unpackFile), result.GetRequiredValue(unpackOutput), output));

        var packInput = new Argument<string>("in-folder")
        {
            Description = "Unpacked folder, with or without bundle.json.",
        };
        var packFile = new Argument<string>("bundle-file") { Description = "The BUNDLE.nnn file to write." };
        var pack = new Command("pack", "Pack <in-folder> into a bundle file.") { packInput, packFile };
        pack.SetAction(result =>
            Pack(result.GetRequiredValue(packInput), result.GetRequiredValue(packFile), output));

        return new Command("bundle", "List, unpack and pack the file archives BUNDLE.000 to BUNDLE.049.")
        {
            list,
            unpack,
            pack,
        };
    }

    private static BundleArchive Load(string file) =>
        BundleArchive.Read(File.ReadAllBytes(file), Path.GetFileName(file));

    private static string Describe(BundleArchive bundle) => bundle.Kind == BundleKind.Data
        ? $"data bundle, {bundle.Entries.Count} files"
        : $"directory-only bundle, {bundle.Entries.Count} files (the data is in the installation source)";

    private static int List(string file, TextWriter output)
    {
        BundleArchive bundle = Load(file);
        output.WriteLine($"{Path.GetFileName(file)}: {Describe(bundle)}");
        foreach (BundleEntry entry in bundle.Entries)
        {
            output.WriteLine($"  {entry.Name,-56} {entry.DataLength,10}");
        }

        return Program.ExitSuccess;
    }

    private static int Unpack(string file, string outFolder, TextWriter output)
    {
        BundleArchive bundle = Load(file);
        BundleFolder.Unpack(bundle, outFolder);
        output.WriteLine(bundle.Kind == BundleKind.Data
            ? $"Unpacked {bundle.Entries.Count} files to {outFolder}."
            : $"Wrote the manifest of {bundle.Entries.Count} entries to {outFolder}; " +
              "a directory-only bundle has no data.");
        return Program.ExitSuccess;
    }

    private static int Pack(string input, string file, TextWriter output)
    {
        if (!Directory.Exists(input))
        {
            throw new DirectoryNotFoundException($"Input folder '{input}' does not exist.");
        }

        BundleArchive bundle = BundleFolder.Pack(input);
        byte[] bytes = bundle.Write();
        string? folder = Path.GetDirectoryName(Path.GetFullPath(file));
        if (folder is not null)
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllBytes(file, bytes);
        output.WriteLine($"Packed {bundle.Entries.Count} files to {file} ({bytes.Length} bytes).");
        return Program.ExitSuccess;
    }
}
