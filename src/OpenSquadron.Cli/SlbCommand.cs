using System.CommandLine;
using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq slb</c>: check the menu views (SLB files) and their scripts.
/// </summary>
internal static class SlbCommand
{
    /// <summary>
    /// Creates the <c>slb</c> command group.
    /// </summary>
    /// <param name="output">Receives the commands' normal output.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output)
    {
        var sources = new Argument<string[]>("source")
        {
            Description = "The game folder (with BUNDLE.000), a folder unpacked by osq bundle unpack, another " +
                "folder, or an SLB or script file. Several sources form one set; an earlier one wins.",
            Arity = ArgumentArity.OneOrMore,
        };
        var root = new Option<string>("--root")
        {
            Description = "The folder that stands for the root of the game's paths (the folder that holds " +
                "SCOUNDREL) for folder and file sources; found from their paths by default.",
        };
        var check = new Command("check", "Check the SLB files (.slb) and scripts (.s) of the sources.")
        {
            sources,
            root,
        };
        check.SetAction(result => Check(result.GetRequiredValue(sources), result.GetValue(root), output));

        return new Command("slb", "Check the menu views (SLB files) and their CLAMI scripts.") { check };
    }

    private static int Check(string[] paths, string? root, TextWriter output)
    {
        BundleFileSet files = SlbSource.Open(paths, root, output);
        var checker = new SlbChecker(files);
        var printed = new HashSet<(SlbLocation, string)>();
        int checkedFiles = 0;
        int errors = 0;
        int warnings = 0;
        var failed = new HashSet<string>(StringComparer.Ordinal);
        foreach (GameFile file in files.List().Where(f => SlbChecker.IsCheckable(f.DisplayPath)))
        {
            ++checkedFiles;
            SlbCheckResult result = checker.Check(file);
            foreach (SlbDiagnostic diagnostic in result.Diagnostics.Where(d => printed.Add((d.Location, d.Code))))
            {
                output.WriteLine(diagnostic.ToString());
                if (diagnostic.Severity == SlbSeverity.Error)
                {
                    ++errors;
                    failed.Add(diagnostic.Location.Path);
                }
                else
                {
                    ++warnings;
                }
            }
        }

        if (checkedFiles == 0)
        {
            throw new IOException($"The sources hold no SLB file (.slb) or script (.s): {string.Join(", ", paths)}.");
        }

        output.WriteLine(
            $"Checked {Count(checkedFiles, "file")}: {Count(errors, "error")}, {Count(warnings, "warning")}.");
        if (errors > 0)
        {
            throw new InvalidDataException($"{Count(failed.Count, "file")} with errors.");
        }

        return Program.ExitSuccess;
    }

    private static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? "" : "s")}";
}
