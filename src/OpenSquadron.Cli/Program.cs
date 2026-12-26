using System.CommandLine;
using System.CommandLine.Parsing;
using OpenSquadron.Core.Interop;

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
        var root = new RootCommand("OpenSquadron tools.")
        {
            DatCommand.Create(output),
            BundleCommand.Create(output),
            TextCommand.Create(output),
            ModelCommand.Create(output),
            SlbCommand.Create(output),
            AudioCommand.Create(output),
        };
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
            or UnauthorizedAccessException or System.Text.Json.JsonException or NativeLibraryException)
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
}
