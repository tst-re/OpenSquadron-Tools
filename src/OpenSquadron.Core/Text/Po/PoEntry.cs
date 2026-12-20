namespace OpenSquadron.Core.Text.Po;

/// <summary>
/// One message of a gettext PO file.
/// </summary>
public sealed class PoEntry
{
    /// <summary>
    /// Gets the translator comments (<c># </c>), without the marker.
    /// </summary>
    public List<string> TranslatorComments { get; } = [];

    /// <summary>
    /// Gets the extracted comments (<c>#.</c>), written by the tool for the translator.
    /// </summary>
    public List<string> ExtractedComments { get; } = [];

    /// <summary>
    /// Gets the references (<c>#:</c>): where the message is used.
    /// </summary>
    public List<string> References { get; } = [];

    /// <summary>
    /// Gets the flags (<c>#,</c>), for example <c>fuzzy</c>.
    /// </summary>
    public List<string> Flags { get; } = [];

    /// <summary>
    /// Gets or sets the context (<c>msgctxt</c>); null when the message has none.
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Gets or sets the source text (<c>msgid</c>).
    /// </summary>
    public string Id { get; set; } = "";

    /// <summary>
    /// Gets or sets the translation (<c>msgstr</c>); empty when the message is not translated.
    /// </summary>
    public string Translation { get; set; } = "";

    /// <summary>
    /// Gets a value indicating whether the translation is marked as needing review (flag <c>fuzzy</c>).
    /// </summary>
    public bool IsFuzzy => Flags.Contains("fuzzy");
}
