namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// The underlay or overlay line of an SLB file: another view, read as a layer.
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
