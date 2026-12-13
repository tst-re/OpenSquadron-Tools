using System.CommandLine;
using System.CommandLine.Parsing;
using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Cli;

/// <summary>
/// Command-line entry point of the OpenSquadron tools.
/// </summary>
internal static class Program
{
    /// <summary>Exit code of a command that finished.</summary>
    internal const int ExitSuccess = 0;

    /// <summary>Exit code of a command that failed; the message is on standard error.</summary>
    internal const int ExitError = 1;

    /// <summary>Exit code for wrong arguments; the errors and the usage are on standard error.</summary>
    internal const int ExitUsage = 2;

    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>
    /// Parses <paramref name="args"/> and runs the command.
    /// </summary>
    /// <param name="args">The command-line arguments, without the program name.</param>
    /// <param name="output">Receives the command's normal output and the help.</param>
    /// <param name="error">Receives error messages and, for wrong arguments, the usage.</param>
    /// <returns><see cref="ExitSuccess"/>, <see cref="ExitError"/> or <see cref="ExitUsage"/>.</returns>
    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        RootCommand root = CreateCommands(output);
        ParseResult result = root.Parse(args);
        if (result.Errors.Count > 0)
        {
            foreach (ParseError parseError in result.Errors)
            {
                error.WriteLine(parseError.Message);
            }

            error.WriteLine();
            WriteHelp(root, result.CommandResult, error);
            return ExitUsage;
        }

        try
        {
            return result.Invoke(new InvocationConfiguration
            {
                Output = output,
                Error = error,
                EnableDefaultExceptionHandler = false,
            });
        }
        catch (Exception e) when (e is IOException or InvalidDataException or NotSupportedException
            or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            error.WriteLine($"error: {e.Message}");
            return ExitError;
        }
    }

    /// <summary>
    /// Writes the help of the command that <paramref name="command"/> belongs to, as <c>--help</c> would print it.
    /// </summary>
    private static void WriteHelp(RootCommand root, CommandResult command, TextWriter writer)
    {
        var path = new List<string>();
        for (SymbolResult? symbol = command; symbol is CommandResult { Parent: not null } named; symbol = named.Parent)
        {
            path.Insert(0, named.Command.Name);
        }

        path.Add("--help");
        root.Parse(path).Invoke(new InvocationConfiguration { Output = writer });
    }

    private static RootCommand CreateCommands(TextWriter output)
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

        var dat = new Command(
            "dat",
            @"List, unpack and pack the resource archive DATA.HDR / DATA.DAT (DATA\OUT in the game folder).")
        {
            list,
            unpack,
            pack,
        };

        return new RootCommand("OpenSquadron tools.") { dat };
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

        return ExitSuccess;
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
        return ExitSuccess;
    }

    private static int Pack(string input, string data, TextWriter output)
    {
        List<DatPackage> packages = DatFolder.Pack(input);
        (byte[] hdr, byte[] dat) = DatArchive.Write(packages);
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(data, "DATA.HDR"), hdr);
        File.WriteAllBytes(Path.Combine(data, "DATA.DAT"), dat);
        output.WriteLine($"Packed {packages.Count} packages to {data} ({dat.Length} bytes).");
        return ExitSuccess;
    }
}
