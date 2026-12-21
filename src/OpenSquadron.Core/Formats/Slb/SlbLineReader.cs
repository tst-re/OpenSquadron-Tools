namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// Reads the lines of an SLB file as <c>stdfile_ReadLine_51D467</c> does, and reports a line that its reader does not
/// take whole.
/// </summary>
internal sealed class SlbLineReader
{
    private readonly byte[] data;
    private readonly string path;
    private readonly List<SlbDiagnostic> diagnostics;
    private int position;
    private int number;

    /// <summary>
    /// Initializes a new instance of the <see cref="SlbLineReader"/> class.
    /// </summary>
    /// <param name="data">The file.</param>
    /// <param name="path">The file's path in messages.</param>
    /// <param name="diagnostics">Receives the problems found.</param>
    public SlbLineReader(byte[] data, string path, List<SlbDiagnostic> diagnostics)
    {
        this.data = data;
        this.path = path;
        this.diagnostics = diagnostics;
    }

    /// <summary>
    /// Gets the number of the last line read; 0 before the first.
    /// </summary>
    public int LineNumber => number;

    /// <summary>
    /// Gets the bytes not read yet.
    /// </summary>
    public ReadOnlySpan<byte> Rest => data.AsSpan(position);

    /// <summary>
    /// Gets the location of a column of the last line read.
    /// </summary>
    public SlbLocation At(int column) => new(path, number, column);

    /// <summary>
    /// Gets the location of a column of a line.
    /// </summary>
    public SlbLocation At(SlbLine line, int column) => new(path, line.Number, column);

    /// <summary>
    /// Reads the next line.
    /// </summary>
    /// <param name="limit">The buffer size the engine reads the line with; it keeps at most
    /// <paramref name="limit"/> - 1 bytes.</param>
    /// <param name="keepsLineEnd">True for a line whose line end becomes part of the read text (script code, text
    /// blocks): losing its LF joins it with the next line.</param>
    /// <returns>The line, or null at the end of the file.</returns>
    public SlbLine? Read(int limit, bool keepsLineEnd = false)
    {
        if (position >= data.Length)
        {
            return null;
        }

        int end = Array.IndexOf(data, (byte)'\n', position);
        int next = end < 0 ? data.Length : end + 1;
        var line = new SlbLine(data[position..next], ++number);
        position = next;

        int kept = limit - 1;
        int content = end < 0 ? line.Bytes.Length : line.Bytes.Length - 1;
        if (content > kept)
        {
            diagnostics.Add(new SlbDiagnostic(
                SlbSeverity.Error,
                SlbCodes.LineTooLong,
                At(kept + 1),
                $"The line is {line.Bytes.Length} bytes long, line end included; the reader keeps {kept} and drops " +
                "the rest."));
        }
        else if (keepsLineEnd && end >= 0 && line.Bytes.Length > kept)
        {
            diagnostics.Add(new SlbDiagnostic(
                SlbSeverity.Error,
                SlbCodes.LineTooLong,
                At(kept + 1),
                $"The line is {line.Bytes.Length} bytes long, line end included; the reader keeps {kept} and drops " +
                "the line feed, so the line runs into the next one."));
        }

        return line;
    }
}
