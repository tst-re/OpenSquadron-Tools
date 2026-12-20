using System.Globalization;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Text;

/// <summary>
/// What the two kinds of translation files share: the header, the kind check and the conversion of a
/// translation to the game's code page.
/// </summary>
internal static class TranslationFile
{
    /// <summary>
    /// The header field that names the kind of translation file.
    /// </summary>
    public const string KindField = "X-Osq-Kind";

    /// <summary>
    /// Creates a catalog with the header of the tools' translation files.
    /// </summary>
    public static PoCatalog Create(string kind, string language)
    {
        var catalog = new PoCatalog();
        catalog.Header.Add(new("Project-Id-Version", "Rogue Squadron 3D"));
        catalog.Header.Add(new("Language", language));
        catalog.Header.Add(new("MIME-Version", "1.0"));
        catalog.Header.Add(new("Content-Type", "text/plain; charset=UTF-8"));
        catalog.Header.Add(new("Content-Transfer-Encoding", "8bit"));
        catalog.Header.Add(new("X-Generator", "osq text export"));
        catalog.Header.Add(new(KindField, kind));
        return catalog;
    }

    /// <summary>
    /// Gets the kind of a translation file from its header.
    /// </summary>
    /// <exception cref="InvalidDataException">The header has no kind, or a character set other than UTF-8.</exception>
    public static string GetKind(PoCatalog catalog, string source)
    {
        string? contentType = catalog.GetHeader("Content-Type");
        if (contentType is not null && contentType.Contains("charset=", StringComparison.OrdinalIgnoreCase) &&
            !contentType.Contains("charset=UTF-8", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{source}: the file must be UTF-8 ({contentType}).");
        }

        return catalog.GetHeader(KindField)
            ?? throw new InvalidDataException(
                $"{source}: the header has no {KindField}; export the file with osq text export.");
    }

    /// <summary>
    /// Converts a translation to the game's code page; adds a problem when a character does not fit.
    /// </summary>
    /// <returns>The bytes, or null after a problem.</returns>
    public static byte[]? Encode(string text, string context, List<string> problems)
    {
        if (text.Contains('\0', StringComparison.Ordinal))
        {
            problems.Add($"{context}: the text contains a NUL character.");
            return null;
        }

        if (!Windows1252.TryEncode(text, out byte[]? bytes, out char unsupported))
        {
            problems.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{context}: '{unsupported}' (U+{(int)unsupported:X4}) is not in the game's code page, Windows-1252."));
            return null;
        }

        return bytes;
    }

    /// <summary>
    /// Throws the collected problems as one error.
    /// </summary>
    /// <exception cref="InvalidDataException">There is at least one problem.</exception>
    public static void ThrowIfAny(List<string> problems, string source)
    {
        if (problems.Count > 0)
        {
            throw new InvalidDataException(
                $"{source}: {problems.Count} problem(s), nothing written:{Environment.NewLine}  " +
                string.Join(Environment.NewLine + "  ", problems));
        }
    }
}
