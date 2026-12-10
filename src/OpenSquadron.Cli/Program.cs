using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Cli;

/// <summary>
/// Command-line entry point of the OpenSquadron tools.
/// </summary>
internal static class Program
{
    private const string Usage = """
        Usage:
          osq dat list   <data-folder>                 List packages and files of DATA.HDR / DATA.DAT.
          osq dat unpack <data-folder> <out-folder>    Unpack every package into <out-folder>.
          osq dat pack   <in-folder> <data-folder>     Pack <in-folder> into DATA.HDR / DATA.DAT.

        <data-folder> holds DATA.HDR and DATA.DAT (DATA\OUT in the game folder).
        """;

    private static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["dat", "list", var data] => List(data),
                ["dat", "unpack", var data, var output] => Unpack(data, output),
                ["dat", "pack", var input, var data] => Pack(input, data),
                _ => ShowUsage(),
            };
        }
        catch (Exception e) when (e is IOException or InvalidDataException or NotSupportedException
            or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
    }

    private static int ShowUsage()
    {
        Console.Error.WriteLine(Usage);
        return 2;
    }

    private static List<DatPackage> Load(string data) => DatArchive.Read(
        File.ReadAllBytes(Path.Combine(data, "DATA.HDR")),
        File.ReadAllBytes(Path.Combine(data, "DATA.DAT")));

    private static int List(string data)
    {
        foreach (DatPackage package in Load(data))
        {
            Console.WriteLine($"{package.Name}/");
            ListLevel(package.Entries, "  ");
        }

        return 0;
    }

    private static void ListLevel(List<DatNode> nodes, string indent)
    {
        foreach (DatNode node in nodes)
        {
            if (node.IsDirectory)
            {
                Console.WriteLine($"{indent}{node.Name}/");
                ListLevel(node.Children, indent + "  ");
            }
            else
            {
                Console.WriteLine($"{indent}{node.Name,-16} {node.Data!.Length,10}  flags 0x{(byte)node.Flags:X2}");
            }
        }
    }

    private static int Unpack(string data, string output)
    {
        List<DatPackage> packages = Load(data);
        DatFolder.Unpack(packages, output);
        Console.WriteLine($"Unpacked {packages.Count} packages to {output}.");
        return 0;
    }

    private static int Pack(string input, string data)
    {
        List<DatPackage> packages = DatFolder.Pack(input);
        (byte[] hdr, byte[] dat) = DatArchive.Write(packages);
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(data, "DATA.HDR"), hdr);
        File.WriteAllBytes(Path.Combine(data, "DATA.DAT"), dat);
        Console.WriteLine($"Packed {packages.Count} packages to {data} ({dat.Length} bytes).");
        return 0;
    }
}
