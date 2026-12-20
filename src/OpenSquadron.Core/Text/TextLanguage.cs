namespace OpenSquadron.Core.Text;

/// <summary>
/// A language of the game's texts.
/// </summary>
/// <param name="Block">Index of the language's block in the TXT tables.</param>
/// <param name="Code">The ISO 639-1 code used in translation files, for example <c>de</c>.</param>
/// <param name="Name">The English name of the language.</param>
/// <param name="LangId">The value of the key <c>LANGID</c> in <c>lngm.dat</c>; null for English, which has no
/// <c>lngm.dat</c>.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md#header"/>
public sealed record TextLanguage(int Block, string Code, string Name, string? LangId)
{
    /// <summary>
    /// Gets the languages of the original game, in block order.
    /// </summary>
    /// <remarks>
    /// The one place that lists the languages: the TXT header has room for five blocks, and the game picks the
    /// mission banners and the <c>LANGID</c> values by these indices.
    /// </remarks>
    public static IReadOnlyList<TextLanguage> All { get; } =
    [
        new(0, "en", "English", null),
        new(1, "de", "German", "de"),
        new(2, "fr", "French", "fr"),
        new(3, "it", "Italian", "it"),
        new(4, "es", "Spanish", "sp"),
    ];

    /// <summary>
    /// Finds a language by its code.
    /// </summary>
    /// <param name="code">The code, case ignored.</param>
    /// <returns>The language, or null.</returns>
    public static TextLanguage? FromCode(string code) =>
        All.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Finds a language by its <c>LANGID</c> value.
    /// </summary>
    /// <param name="langId">The value, case ignored.</param>
    /// <returns>The language, or null.</returns>
    public static TextLanguage? FromLangId(string langId) =>
        All.FirstOrDefault(l => string.Equals(l.LangId, langId, StringComparison.OrdinalIgnoreCase));
}
