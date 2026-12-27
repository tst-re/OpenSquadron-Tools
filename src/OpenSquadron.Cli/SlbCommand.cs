using System.CommandLine;
using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Origins;
using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq slb</c>: check the menu views (SLB files) and their scripts, and find where the scripts use a name.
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

        var name = new Argument<string>("name")
        {
            Description = "The name of a function, constant, procedure, variable, object or view file.",
        };
        var view = new Option<string[]>("--view")
        {
            Description = "A view to start from instead of the three that the game opens itself, by the path the " +
                @"game uses, for example rogue\config\audio.slb; can be repeated.",
        };
        var origins = new Option<bool>("--origins")
        {
            Description = "List also where the values of each usage may come from: the arguments of a call, the " +
                "value that is read or written.",
        };
        var usages = new Command("usages", "List every place where the scripts of the game's views use a name.")
        {
            name,
            sources,
            root,
            view,
            origins,
        };
        usages.SetAction(result => Usages(
            result.GetRequiredValue(name),
            result.GetRequiredValue(sources),
            result.GetValue(root),
            result.GetValue(view) is { Length: > 0 } views ? views : SlbViewSet.StartViews,
            result.GetValue(origins),
            output));

        return new Command("slb", "Check the menu views (SLB files) and their CLAMI scripts, and find usages in them.")
        {
            check,
            usages,
        };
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

    private static int Usages(
        string name, string[] paths, string? root, IReadOnlyList<string> start, bool showOrigins, TextWriter output)
    {
        SlbViewSet set = SlbViewSet.Load(SlbSource.Open(paths, root, output), start);
        if (set.Views.Count == 0)
        {
            throw new FileNotFoundException(
                $"The sources hold none of the views to start from: {string.Join(", ", start)} (see --view, --root).");
        }

        ClamiSymbolIndex index = ClamiSymbolIndex.Build(set);
        List<ClamiSymbol> symbols = [.. index.Find(name)];
        ClamiOriginIndex? origins = showOrigins ? ClamiOriginIndex.Build(set, index) : null;
        foreach (ClamiSymbol symbol in symbols)
        {
            List<string> views = [.. set.Views.Select(v => v.Name)
                .Where(v => symbol.Usages.Any(u => u.Views.Contains(v)))];
            output.WriteLine(
                $"{Describe(symbol)} {symbol.Name}: {Count(symbol.Usages.Count, "usage")} in {ListViews(views, set)}");
            foreach (ClamiUsage usage in symbol.Usages)
            {
                bool isInViewFile = usage.Views.Count == 1 &&
                    FileNameOf(usage.Location.Path).Equals(usage.Views[0], StringComparison.OrdinalIgnoreCase);
                string only = usage.Views.Count < views.Count && !isInViewFile
                    ? $" [{string.Join(", ", usage.Views)}]"
                    : "";
                output.WriteLine($"{usage.Location}: {Describe(usage.Kind)}: {usage.Text}{only}");
                foreach (ClamiValueOrigins value in origins?.Of(symbol, usage) ?? [])
                {
                    output.WriteLine("    " + Describe(value));
                }
            }

            output.WriteLine();
        }

        WriteGaps(set, output);
        if (symbols.Count == 0)
        {
            throw new InvalidDataException($"No script of the {Count(set.Views.Count, "view")} uses '{name}'.");
        }

        output.WriteLine($"Found {Count(symbols.Count, "symbol")} with " +
            $"{Count(symbols.Sum(s => s.Usages.Count), "usage")} in {Count(set.Views.Count, "view")}.");
        return Program.ExitSuccess;
    }

    /// <summary>
    /// Says what the list of usages cannot contain: views that do not exist or are not known, and scripts with errors.
    /// </summary>
    private static void WriteGaps(SlbViewSet set, TextWriter output)
    {
        foreach (SlbReference reference in set.Missing)
        {
            output.WriteLine($"{reference.Location}: note: The view '{reference.Path}' does not exist.");
        }

        foreach (SlbLocation location in set.Unresolved)
        {
            output.WriteLine($"{location}: note: The view this call opens is known only when the script runs.");
        }

        foreach (SlbCheckResult result in set.Views.SelectMany(v => v.WithLayers).Select(v => v.Result)
            .Distinct().Where(r => r.ErrorCount > 0))
        {
            output.WriteLine($"{result.File.DisplayPath}: note: The view has {Count(result.ErrorCount, "error")}, " +
                "so usages may be missing (see osq slb check).");
        }
    }

    private static string ListViews(List<string> views, SlbViewSet set) =>
        views.Count == set.Views.Count && views.Count > 1 ? $"all {views.Count} views" : string.Join(", ", views);

    private static string Describe(ClamiSymbol symbol) => (symbol.Kind, symbol.Scope) switch
    {
        (ClamiSymbolKind.Function, _) => "builtin function",
        (ClamiSymbolKind.Constant, _) => "builtin constant",
        (ClamiSymbolKind.Procedure, ClamiScope.Static) => "static procedure",
        (ClamiSymbolKind.Procedure, ClamiScope.Public) => "public procedure",
        (ClamiSymbolKind.Procedure, _) => "procedure",
        (ClamiSymbolKind.Variable, ClamiScope.Local) => "local variable",
        (ClamiSymbolKind.Variable, ClamiScope.Static) => "static variable",
        (ClamiSymbolKind.Variable, ClamiScope.Public) => "public variable",
        (ClamiSymbolKind.Variable, _) => "variable of the view",
        (ClamiSymbolKind.Parameter, _) => "parameter",
        (ClamiSymbolKind.ViewObject, _) => "object",
        (ClamiSymbolKind.View, _) => "view",
        _ => "unknown name",
    };

    private static string Describe(ClamiUsageKind kind) => kind switch
    {
        ClamiUsageKind.Declaration => "declaration",
        ClamiUsageKind.Call => "call",
        ClamiUsageKind.Read => "read",
        ClamiUsageKind.Write => "write",
        ClamiUsageKind.ReadWrite => "read and write",
        ClamiUsageKind.Address => "address",
        ClamiUsageKind.Text => "name in a string",
        _ => "reference",
    };

    /// <summary>
    /// Writes the sources of a value by kind: numbers, constants and strings as they are, the others by their
    /// place.
    /// </summary>
    private static string Describe(ClamiValueOrigins value)
    {
        string label = value.Argument == 0
            ? "value"
            : $"argument {value.Argument}{(value.Parameter.Length > 0 ? $" ({value.Parameter})" : "")}";
        IEnumerable<string> kinds = value.Origins.GroupBy(o => o.Kind).Select(g => $"{Describe(g.Key)}: " +
            string.Join(", ", g.Select(o => Describe(o, PlaceOf(o, value))).Distinct(StringComparer.Ordinal)));
        return $"{label} from {string.Join("; ", kinds)}";
    }

    private static string Describe(ClamiOriginSource origin, string place) => origin.Kind switch
    {
        ClamiOriginKind.Number or ClamiOriginKind.Constant or ClamiOriginKind.Text => origin.Text,
        ClamiOriginKind.ObjectBounds or ClamiOriginKind.Mouse or ClamiOriginKind.ComposedText => place,
        _ => $"{origin.Text} at {place}",
    };

    /// <summary>
    /// Gets the place of a source with the file name only, or with the path when another source of the value is in
    /// another file of this name.
    /// </summary>
    private static string PlaceOf(ClamiOriginSource origin, ClamiValueOrigins value)
    {
        string file = FileNameOf(origin.Location.Path);
        return value.Origins.Any(o => o.Location.Path != origin.Location.Path && FileNameOf(o.Location.Path) == file)
            ? origin.Location.ToString()
            : $"{file}:{origin.Location.Line}:{origin.Location.Column}";
    }

    private static string FileNameOf(string path) => path[(path.LastIndexOfAny(['/', '\\']) + 1)..];

    private static string Describe(ClamiOriginKind kind) => kind switch
    {
        ClamiOriginKind.Number => "number",
        ClamiOriginKind.Constant => "constant",
        ClamiOriginKind.Text => "text",
        ClamiOriginKind.ComposedText => "composed text",
        ClamiOriginKind.ObjectBounds => "bounds of an object",
        ClamiOriginKind.Mouse => "mouse",
        ClamiOriginKind.Game => "game",
        ClamiOriginKind.Address => "address",
        ClamiOriginKind.NotSet => "never set",
        ClamiOriginKind.NotCalled => "never called",
        _ => "unknown",
    };

    private static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? "" : "s")}";
}
