using OpenSquadron.Core.Formats.Clami.Syntax;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A view the game opens, with the views it shows as layers.
/// </summary>
/// <param name="Reference">The path of the view and the first place that names it.</param>
/// <param name="Result">The view and its problems.</param>
/// <param name="Layers">The underlays and overlays, their own ones included, each once.</param>
public sealed record SlbGameView(SlbReference Reference, SlbCheckResult Result, IReadOnlyList<SlbGameView> Layers)
{
    /// <summary>
    /// Gets the name of the view in its set: that of its file, or the path when the set has another view with this
    /// file name.
    /// </summary>
    public string Name { get; init; } = FileNameOf(Reference.Path);

    /// <summary>
    /// Gets the view, then its layers.
    /// </summary>
    public IEnumerable<SlbGameView> WithLayers => Layers.Prepend(this);

    /// <summary>
    /// Gets the syntax trees of the view's own scripts: of its objects, then Enter, Loop and Exit.
    /// </summary>
    public IEnumerable<ClamiSyntaxTree> Scripts => Result.View is null
        ? []
        : Result.View.Objects.Select(o => o.Script).Concat(Result.View.ViewScripts)
            .Select(b => b.Syntax).OfType<ClamiSyntaxTree>();

    /// <summary>
    /// Gets the file name of a path of the game, the part after the last <c>\</c>.
    /// </summary>
    /// <param name="path">The path.</param>
    public static string FileNameOf(string path) => path[(path.LastIndexOf('\\') + 1)..].Trim();
}
