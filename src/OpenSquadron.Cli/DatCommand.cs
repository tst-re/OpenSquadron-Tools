using System.CommandLine;
using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq dat</c>: list, unpack and pack <c>DATA.HDR</c> / <c>DATA.DAT</c>.
/// </summary>
internal static class DatCommand
{
    /// <summary>
    /// Creates the <c>dat</c> command group.
    /// </summary>
    /// <param name="output">Receives the commands' normal output.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output)
    {
        var listData = new Argument<string>("data-folder") { Description = "Folder with DATA.HDR and DATA.DAT." };
        var list = new Command("list", "List packages and files of DATA.HDR / DATA.DAT.") { listData };
        list.SetAction(result => List(result.GetRequiredValue(listData), output));

        var unpackData = new Argument<string>("data-folder") { Description = "Folder with DATA.HDR and DATA.DAT." };
        var unpackOutput = new Argument<string>("out-folder") { Description = "Empty or missing output folder." };
        var unpack = new Command("unpack", "Unpack every package into <out-folder>.") { unpackData, unpackOutput };
        unpack.SetAction(result =>
            Unpack(result.GetRequiredValue(unpackData), result.GetRequiredValue(unpackOutput), output));

        var packInput = new Argument<string>("in-folder")
        {
            Description = "Unpacked folder, with or without dat-hdr.json.",
        };
        var packData = new Argument<string>("data-folder")
        {
            Description = "Folder that receives DATA.HDR and DATA.DAT.",
        };
        var pack = new Command("pack", "Pack <in-folder> into DATA.HDR / DATA.DAT.") { packInput, packData };
        pack.SetAction(result =>
            Pack(result.GetRequiredValue(packInput), result.GetRequiredValue(packData), output));

        return new Command(
            "dat",
            @"List, unpack and pack the resource archive DATA.HDR / DATA.DAT (DATA\OUT in the game folder).")
        {
            list,
            unpack,
            pack,
        };
    }

    private static List<DatPackage> Load(string data) => DatArchive.Read(
        File.ReadAllBytes(Path.Combine(data, "DATA.HDR")),
        File.ReadAllBytes(Path.Combine(data, "DATA.DAT")));

    private static int List(string data, TextWriter output)
    {
        foreach (DatPackage package in Load(data))
        {
            output.WriteLine($"{package.Name}/");
            ListLevel(package.Entries, "  ", output);
        }

        return Program.ExitSuccess;
    }

    private static void ListLevel(List<DatNode> nodes, string indent, TextWriter output)
    {
        foreach (DatNode node in nodes)
        {
            if (node.IsDirectory)
            {
                output.WriteLine($"{indent}{node.Name}/");
                ListLevel(node.Children, indent + "  ", output);
            }
            else
            {
                output.WriteLine($"{indent}{node.Name,-16} {node.Data!.Length,10}  flags 0x{(byte)node.Flags:X2}");
            }
        }
    }

    private static int Unpack(string data, string outFolder, TextWriter output)
    {
        List<DatPackage> packages = Load(data);
        DatFolder.Unpack(packages, outFolder);
        output.WriteLine($"Unpacked {packages.Count} packages to {outFolder}.");
        return Program.ExitSuccess;
    }

    private static int Pack(string input, string data, TextWriter output)
    {
        List<DatPackage> packages = DatFolder.Pack(input);
        (byte[] hdr, byte[] dat) = DatArchive.Write(packages);
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(data, "DATA.HDR"), hdr);
        File.WriteAllBytes(Path.Combine(data, "DATA.DAT"), dat);
        output.WriteLine($"Packed {packages.Count} packages to {data} ({dat.Length} bytes).");
        return Program.ExitSuccess;
    }
}
