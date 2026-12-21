namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// A text of the form <c>/KEY/fallback</c> in a view: the text of a TEXT object or a string literal of a script.
/// </summary>
/// <param name="Key">The key, upper-cased as the game looks it up in <c>language.tab</c>.</param>
/// <param name="Fallback">The text after the key, shown when the key is not found; for a literal, after its escapes
/// are decoded.</param>
/// <param name="InScript">True for a string literal of a script, false for the text block of a TEXT object.</param>
/// <param name="Location">Where the text starts.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#localized-texts"/>
public sealed record SlbKeyedString(string Key, byte[] Fallback, bool InScript, SlbLocation Location);
