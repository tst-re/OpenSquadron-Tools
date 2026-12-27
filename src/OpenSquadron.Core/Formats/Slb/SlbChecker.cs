using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami;
using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// Checks SLB files and CLAMI script files against the rules of the format document: the lines of the container,
/// the view references, and in every script the preprocessor directives, the tokens, the brackets and the statements.
/// </summary>
/// <remarks>
/// The names in the scripts (variables, procedures, builtin functions) are not looked up.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md"/>
public sealed class SlbChecker
{
    /// <summary>
    /// The deepest chain of view references the engine follows (<c>SWE_MAX_VIEW_NESTING</c>): a view at this depth
    /// is not read.
    /// </summary>
    public const int MaxViewNesting = 8;

    private readonly BundleFileSet? files;
    private readonly Dictionary<string, SlbReference[]> references = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="SlbChecker"/> class.
    /// </summary>
    /// <param name="files">The files that view references, <c>XCODE</c> blocks and <c>#include</c> directives are
    /// looked up in; null when paths cannot be looked up.</param>
    public SlbChecker(BundleFileSet? files)
    {
        this.files = files;
    }

    /// <summary>
    /// Returns whether a file is one the checker reads: an SLB file (<c>.slb</c>) or a script file (<c>.s</c>).
    /// </summary>
    /// <param name="path">The file's name or path.</param>
    public static bool IsCheckable(string path) => IsView(path) ||
        path.EndsWith(".s", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Checks one file: an SLB file as a view, any other file as one script.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>What was found.</returns>
    public SlbCheckResult Check(GameFile file)
    {
        var diagnostics = new List<SlbDiagnostic>();
        if (!IsView(file.DisplayPath))
        {
            var keyedStrings = new List<SlbKeyedString>();
            var text = new ClamiText();
            byte[] bytes = file.Read();
            int index = text.AddFile(new ClamiSourceFile(file.DisplayPath, file.Name, -1, null));
            text.Code.AddRange(bytes);
            text.Origins.AddRange(ClamiText.OriginsOf(bytes, index));
            ClamiSyntaxTree script = ClamiScript.Check(text, files, diagnostics, keyedStrings);
            return new SlbCheckResult(file, null, Distinct(diagnostics), keyedStrings) { Script = script };
        }

        SlbFile view = SlbParser.Parse(file, files, checkScripts: true, diagnostics);
        foreach (SlbReference? reference in (SlbReference?[])[view.Underlay, view.Overlay])
        {
            if (reference is not null)
            {
                CheckReference(file, reference, diagnostics);
            }
        }

        return new SlbCheckResult(file, view, Distinct(diagnostics), view.KeyedStrings);
    }

    private static bool IsView(string path) => path.EndsWith(".slb", StringComparison.OrdinalIgnoreCase);

    private static List<SlbDiagnostic> Distinct(List<SlbDiagnostic> diagnostics)
    {
        var seen = new HashSet<(SlbLocation, string)>();
        return [.. diagnostics.Where(d => seen.Add((d.Location, d.Code)))];
    }

    private void CheckReference(GameFile file, SlbReference reference, List<SlbDiagnostic> diagnostics)
    {
        if (files is null || !files.HasNames)
        {
            diagnostics.Add(new SlbDiagnostic(SlbSeverity.Warning, SlbCodes.NotResolved, reference.Location,
                $"The view '{reference.Path}' is not looked up: no source gives the game's paths (see --root)."));
            return;
        }

        GameFile? target = files.Find(reference.Path);
        if (target is null)
        {
            diagnostics.Add(new SlbDiagnostic(SlbSeverity.Error, SlbCodes.FileNotFound, reference.Location,
                $"The view '{reference.Path}' does not exist."));
            return;
        }

        var chain = new List<GameFile> { file };
        if (FollowChain(target, chain) is string problem)
        {
            diagnostics.Add(new SlbDiagnostic(SlbSeverity.Error, SlbCodes.ReferenceChain, reference.Location,
                problem));
        }
    }

    /// <summary>
    /// Follows the references of a view; <paramref name="chain"/> holds the views that refer to it, the checked
    /// file first.
    /// </summary>
    /// <returns>The first problem of the chain, or null.</returns>
    private string? FollowChain(GameFile view, List<GameFile> chain)
    {
        if (chain.Any(v => v.Name is not null && v.Name == view.Name))
        {
            return $"The chain of view references comes back to {view.DisplayPath}: " +
                string.Join(" -> ", chain.Append(view).Select(v => Path.GetFileName(v.DisplayPath))) + ".";
        }

        if (chain.Count >= MaxViewNesting)
        {
            return $"The chain of view references is {chain.Count} views deep at {view.DisplayPath}; the game reads " +
                $"views {MaxViewNesting - 1} references deep at most.";
        }

        chain.Add(view);
        foreach (SlbReference reference in ReferencesOf(view))
        {
            if (files!.Find(reference.Path) is GameFile next && FollowChain(next, chain) is string problem)
            {
                return problem;
            }
        }

        chain.RemoveAt(chain.Count - 1);
        return null;
    }

    private SlbReference[] ReferencesOf(GameFile view)
    {
        string key = view.Name ?? view.DisplayPath;
        if (!references.TryGetValue(key, out SlbReference[]? found))
        {
            SlbFile read = SlbParser.Parse(view, files, checkScripts: false, []);
            found = [.. ((SlbReference?[])[read.Underlay, read.Overlay]).OfType<SlbReference>()];
            references[key] = found;
        }

        return found;
    }
}
