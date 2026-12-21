namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A place in a file: its path as shown in messages, the line and the column, both counted from 1.
/// </summary>
/// <param name="Path">The path of the file, as shown in messages.</param>
/// <param name="Line">The line, from 1.</param>
/// <param name="Column">The column, from 1, in bytes (a TAB is one column).</param>
public readonly record struct SlbLocation(string Path, int Line, int Column)
{
    /// <summary>
    /// Formats the location as <c>path:line:column</c>.
    /// </summary>
    /// <returns>The location.</returns>
    public override string ToString() => $"{Path}:{Line}:{Column}";
}
