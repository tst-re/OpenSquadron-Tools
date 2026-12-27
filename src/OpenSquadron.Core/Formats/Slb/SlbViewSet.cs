using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami;
using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// The views the game can open: from the start views through the goto fields of the objects and the <c>ViewGoto</c>
/// calls of the scripts, each with its layers.
/// </summary>
/// <remarks>
/// The arguments of <c>ViewGoto</c> are followed when they are string literals or unchanged parameters of the
/// procedure with the call; other calls are in <see cref="Unresolved"/>.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#variants"/>
public sealed class SlbViewSet
{
    /// <summary>
    /// The builtin function that opens a view.
    /// </summary>
    internal const string GotoFunction = "ViewGoto";

    private readonly BundleFileSet files;
    private readonly SlbChecker checker;
    private readonly Dictionary<string, SlbCheckResult?> results = new(StringComparer.Ordinal);
    private readonly List<SlbGameView> views = [];
    private readonly List<SlbReference> missing = [];
    private readonly List<SlbLocation> unresolved = [];
    private readonly List<SlbViewCall> calls = [];
    private readonly List<SlbViewCall> publicGotos = [];

    private SlbViewSet(BundleFileSet files)
    {
        this.files = files;
        checker = new SlbChecker(files);
    }

    /// <summary>
    /// Gets the paths of the views the game opens itself (<c>FettMain.c</c>).
    /// </summary>
    public static IReadOnlyList<string> StartViews { get; } =
        [@"rogue\rogueLogin_P.slb", @"rogue\rogueTitle2_P.slb", @"rogue\config\general_P.slb"];

    /// <summary>
    /// Gets the views, in the order found. A view that is only a layer is not among them.
    /// </summary>
    public IReadOnlyList<SlbGameView> Views => views;

    /// <summary>
    /// Gets the views that are named but do not exist, each once, with the first place that names it.
    /// </summary>
    public IReadOnlyList<SlbReference> Missing => missing;

    /// <summary>
    /// Gets the <c>ViewGoto</c> calls whose view is not known without running the script.
    /// </summary>
    public IReadOnlyList<SlbLocation> Unresolved => unresolved;

    /// <summary>
    /// Finds the views.
    /// </summary>
    /// <param name="files">The files of the game.</param>
    /// <param name="start">The paths of the views to start from, as the game opens them.</param>
    /// <returns>The views.</returns>
    public static SlbViewSet Load(BundleFileSet files, IEnumerable<string> start)
    {
        var set = new SlbViewSet(files);
        var waiting = new Queue<SlbReference>(start.Select(p => new SlbReference("", p, new SlbLocation(p, 1, 1))));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        do
        {
            while (waiting.TryDequeue(out SlbReference? reference))
            {
                if (seen.Add(BundleFileSet.ToEntryName(reference.Path)) && set.Read(reference) is SlbCheckResult result)
                {
                    var layers = new List<SlbGameView>();
                    set.AddLayers(result, layers, [BundleFileSet.ToEntryName(reference.Path)]);
                    var view = new SlbGameView(reference, result, layers);
                    set.views.Add(view);
                    set.TargetsOf(view).ForEach(waiting.Enqueue);
                }
            }

            // A public procedure can be called from any view, also from one found later.
            foreach (SlbReference target in set.publicGotos.SelectMany(g => set.TargetsOf(g, set.calls)).ToList())
            {
                if (!seen.Contains(BundleFileSet.ToEntryName(target.Path)))
                {
                    waiting.Enqueue(target);
                }
            }
        }
        while (waiting.Count > 0);

        for (int i = 0; i < set.views.Count; i++)
        {
            SlbGameView view = set.views[i];
            set.views[i] = view with
            {
                Name = set.NameOf(view.Reference),
                Layers = [.. view.Layers.Select(l => l with { Name = set.NameOf(l.Reference) })],
            };
        }

        return set;
    }

    /// <summary>
    /// Gets the name of a view: that of its file, or the path when the set names another view with this file name.
    /// </summary>
    /// <param name="reference">The view, one of the set or of <see cref="Missing"/>.</param>
    public string NameOf(SlbReference reference)
    {
        string fileName = SlbGameView.FileNameOf(reference.Path);
        string ending = @"\" + BundleFileSet.ToUpperAscii(fileName);
        return results.Keys.Count(k => k.EndsWith(ending, StringComparison.Ordinal)) > 1 ? reference.Path : fileName;
    }

    private SlbCheckResult? Read(SlbReference reference)
    {
        string name = BundleFileSet.ToEntryName(reference.Path);
        if (!results.TryGetValue(name, out SlbCheckResult? result))
        {
            result = files.Find(reference.Path) is GameFile file ? checker.Check(file) : null;
            results[name] = result;
            if (result is null)
            {
                missing.Add(reference);
            }
        }

        return result;
    }

    private void AddLayers(SlbCheckResult result, List<SlbGameView> layers, HashSet<string> seen)
    {
        foreach (SlbReference reference in
            ((SlbReference?[])[result.View?.Underlay, result.View?.Overlay]).OfType<SlbReference>())
        {
            if (seen.Add(BundleFileSet.ToEntryName(reference.Path)) && Read(reference) is SlbCheckResult layer)
            {
                layers.Add(new SlbGameView(reference, layer, []));
                AddLayers(layer, layers, seen);
            }
        }
    }

    private List<SlbReference> TargetsOf(SlbGameView view)
    {
        var targets = new List<SlbReference>();
        foreach (SlbObject item in view.WithLayers.SelectMany(v => v.Result.View?.Objects ?? []))
        {
            if (item.Texts.GetValueOrDefault("gotoFileName") is { Length: > 0 } fileName)
            {
                targets.Add(new SlbReference(
                    item.Texts.GetValueOrDefault("gotoBasePath") ?? "", fileName, item.Location));
            }
        }

        var viewCalls = new List<SlbViewCall>();
        foreach (ClamiSyntaxTree tree in view.WithLayers.SelectMany(v => v.Scripts))
        {
            CollectCalls(tree.Statements, null, false, viewCalls);
        }

        calls.AddRange(viewCalls);
        foreach (SlbViewCall call in viewCalls.Where(c => c.Call.Name == GotoFunction))
        {
            if (call.IsInPublicProcedure)
            {
                publicGotos.Add(call);
            }
            else
            {
                targets.AddRange(TargetsOf(call, viewCalls));
            }
        }

        return targets;
    }

    /// <summary>
    /// Finds the views of a <c>ViewGoto</c> call: its own, or one for each call of the procedure when the arguments
    /// are parameters.
    /// </summary>
    private List<SlbReference> TargetsOf(SlbViewCall viewGoto, List<SlbViewCall> callers)
    {
        ClamiExpression? path = viewGoto.Call.Arguments.ElementAtOrDefault(0);
        ClamiExpression? file = viewGoto.Call.Arguments.ElementAtOrDefault(1);
        int pathParameter = ParameterIndex(path, viewGoto.Procedure);
        int fileParameter = ParameterIndex(file, viewGoto.Procedure);
        IEnumerable<(ClamiExpression? Path, ClamiExpression? File, SlbLocation Location)> sources =
            pathParameter < 0 && fileParameter < 0
                ? [(path, file, viewGoto.Call.Span.Location)]
                : callers.Where(c => c.Call.Name == viewGoto.Procedure!.Name).Select(c => (
                    pathParameter < 0 ? path : c.Call.Arguments.ElementAtOrDefault(pathParameter),
                    fileParameter < 0 ? file : c.Call.Arguments.ElementAtOrDefault(fileParameter),
                    c.Call.Span.Location));
        var targets = new List<SlbReference>();
        foreach ((ClamiExpression? pathSource, ClamiExpression? fileSource, SlbLocation location) in sources)
        {
            if (ClamiString.ValueOf(pathSource) is string basePath && ClamiString.ValueOf(fileSource) is string name)
            {
                targets.Add(new SlbReference(basePath, name, location));
            }
            else if (!unresolved.Contains(location))
            {
                unresolved.Add(location);
            }
        }

        return targets;
    }

    /// <summary>
    /// Gets the index of the parameter that an argument is; -1 for any other expression and for a parameter that the
    /// procedure changes.
    /// </summary>
    private static int ParameterIndex(ClamiExpression? argument, ClamiProcedure? procedure)
    {
        for (int i = 0; argument is ClamiName name && i < (procedure?.Parameters.Count ?? 0); i++)
        {
            if (procedure!.Parameters[i].Name == name.Name)
            {
                return Changes(procedure.Body, name.Name) ? -1 : i;
            }
        }

        return -1;
    }

    private static bool Changes(ClamiNode node, string name)
    {
        ClamiExpression? target = node switch
        {
            ClamiAssignment n => n.Target,
            ClamiPostfix n => n.Operand,
            ClamiPrefix { Operator: "&" or "++" or "--" } n => n.Operand,
            _ => null,
        };
        while (target is ClamiParenthesized parenthesized)
        {
            target = parenthesized.Inner;
        }

        return target is ClamiName changed && changed.Name == name ||
            node is ClamiVariable { Initializers.Count: > 0 } variable && variable.Name == name ||
            ClamiNodes.ChildrenOf(node).Any(c => Changes(c, name));
    }

    private static void CollectCalls(
        IEnumerable<ClamiNode> nodes, ClamiProcedure? procedure, bool isPublic, List<SlbViewCall> calls)
    {
        foreach (ClamiNode node in nodes)
        {
            if (node is ClamiCall call)
            {
                calls.Add(new SlbViewCall(call, procedure, isPublic));
            }

            CollectCalls(
                ClamiNodes.ChildrenOf(node),
                node as ClamiProcedure ?? procedure,
                node is ClamiDeclaration { Procedure: not null } declaration
                    ? declaration.Modifier == ClamiModifier.Public
                    : isPublic,
                calls);
        }
    }
}
