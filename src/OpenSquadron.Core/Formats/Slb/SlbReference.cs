namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A view named by an SLB file (underlay, overlay or goto field), by a script or as a start view.
/// </summary>
/// <param name="BasePath">The base path, ending with <c>\</c>.</param>
/// <param name="FileName">The file name.</param>
/// <param name="Location">The line of the reference.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#underlay-and-overlay"/>
public sealed record SlbReference(string BasePath, string FileName, SlbLocation Location)
{
    /// <summary>
    /// Gets the path the game opens: the base path and the file name joined without a separator.
    /// </summary>
    public string Path => BasePath + FileName;
}
