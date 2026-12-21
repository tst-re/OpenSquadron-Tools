using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// The code of one script while it is preprocessed: its bytes and, for each byte, the file, line and column it comes
/// from.
/// </summary>
internal sealed class ClamiText
{
    /// <summary>
    /// Gets the code.
    /// </summary>
    public List<byte> Code { get; } = [];

    /// <summary>
    /// Gets the origin of each byte of <see cref="Code"/>.
    /// </summary>
    public List<ClamiOrigin> Origins { get; } = [];

    /// <summary>
    /// Gets the files the code comes from.
    /// </summary>
    public List<ClamiSourceFile> Files { get; } = [];

    /// <summary>
    /// Adds a file to <see cref="Files"/>.
    /// </summary>
    /// <returns>Its index.</returns>
    public int AddFile(ClamiSourceFile file)
    {
        Files.Add(file);
        return Files.Count - 1;
    }

    /// <summary>
    /// Appends one line of a file to the code.
    /// </summary>
    /// <param name="bytes">The line, line end included.</param>
    /// <param name="file">The index of the file.</param>
    /// <param name="line">The line number in the file.</param>
    public void AppendLine(ReadOnlySpan<byte> bytes, int file, int line)
    {
        for (int i = 0; i < bytes.Length; i++)
        {
            Code.Add(bytes[i]);
            Origins.Add(new ClamiOrigin(file, line, i + 1));
        }
    }

    /// <summary>
    /// Builds the bytes and origins of a whole file, counting its lines from 1.
    /// </summary>
    /// <param name="bytes">The file.</param>
    /// <param name="file">The index of the file.</param>
    /// <returns>The origin of each byte.</returns>
    public static List<ClamiOrigin> OriginsOf(ReadOnlySpan<byte> bytes, int file)
    {
        var origins = new List<ClamiOrigin>(bytes.Length);
        int line = 1;
        int column = 1;
        foreach (byte b in bytes)
        {
            origins.Add(new ClamiOrigin(file, line, column));
            if (b == '\n')
            {
                ++line;
                column = 1;
            }
            else
            {
                ++column;
            }
        }

        return origins;
    }

    /// <summary>
    /// Gets the location of a byte of the code; past the end, the location after the last byte.
    /// </summary>
    public SlbLocation Location(int offset)
    {
        if (Origins.Count == 0)
        {
            return new SlbLocation(Files[0].DisplayPath, 1, 1);
        }

        ClamiOrigin origin = offset < Origins.Count
            ? Origins[offset]
            : Origins[^1] with { Column = Origins[^1].Column + 1 };
        return new SlbLocation(Files[origin.File].DisplayPath, origin.Line, origin.Column);
    }

    /// <summary>
    /// Gets the <c>#include</c> in the first file through which a byte of the code was included; null for a byte of
    /// the first file.
    /// </summary>
    public SlbLocation? IncludedFrom(int offset)
    {
        if (Origins.Count == 0)
        {
            return null;
        }

        int file = Origins[Math.Min(offset, Origins.Count - 1)].File;
        SlbLocation? at = null;
        while (Files[file].Parent >= 0)
        {
            at = Files[file].IncludedAt;
            file = Files[file].Parent;
        }

        return at;
    }

    /// <summary>
    /// Creates a diagnostic for a byte of the code.
    /// </summary>
    public SlbDiagnostic Diagnostic(SlbSeverity severity, string code, int offset, string message) =>
        new(severity, code, Location(offset), message, IncludedFrom(offset));
}
