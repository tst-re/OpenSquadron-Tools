using OpenSquadron.Core.Formats.Tab;
using OpenSquadron.Core.Formats.Txt;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Text;

/// <summary>
/// Translation files of <c>lngm.dat</c>: the overrides of the keyed English strings of the TXT tables, one message
/// per key.
/// </summary>
/// <remarks>
/// The game shows the <c>lngm.dat</c> value of a key in place of the English default text of every string with
/// that key, in all three tables; this is how the localized releases translate the game, and how a language
/// without a TXT block is added. The source text of a message is the English default of the key's first string.
/// Keys of <c>lngm.dat</c> that no TXT string uses are not exported; an import keeps their lines.
/// </remarks>
public static class LngmTranslation
{
    /// <summary>
    /// The kind of translation file, in the header field <c>X-Osq-Kind</c>.
    /// </summary>
    public const string Kind = "lngm";

    /// <summary>
    /// The key of <c>lngm.dat</c> that names the language.
    /// </summary>
    public const string LangIdKey = "LANGID";

    /// <summary>
    /// Exports the keyed English strings with their <c>lngm.dat</c> overrides.
    /// </summary>
    /// <param name="resources">The TXT tables; their first block gives the keys and the English texts.</param>
    /// <param name="lngm">The installed <c>lngm.dat</c>, or null for a template without translations.</param>
    /// <returns>The translation file.</returns>
    public static PoCatalog Export(IReadOnlyList<TxtResource> resources, TabFile? lngm)
    {
        string language = "";
        byte[]? langId = lngm?.Find(LangIdKey);
        if (langId is not null)
        {
            string value = Windows1252.Decode(langId);
            language = TextLanguage.FromLangId(value)?.Code ?? value;
        }

        PoCatalog catalog = TranslationFile.Create(Kind, language);
        foreach ((string key, List<(string Reference, byte[] Default)> uses) in CollectKeys(resources))
        {
            byte[]? value = lngm?.Find(key);
            var entry = new PoEntry
            {
                Context = key,
                Id = Windows1252.Decode(uses[0].Default),
                Translation = value is null ? "" : Windows1252.Decode(value),
            };
            entry.References.AddRange(uses.Select(u => u.Reference));
            foreach ((string reference, byte[] text) in uses.Skip(1))
            {
                if (!text.AsSpan().SequenceEqual(uses[0].Default))
                {
                    entry.ExtractedComments.Add($"{reference} has another English text: {Windows1252.Decode(text)}");
                }
            }

            catalog.Entries.Add(entry);
        }

        return catalog;
    }

    /// <summary>
    /// Imports a translation file into <c>lngm.dat</c>. Nothing changes when the file has a problem.
    /// </summary>
    /// <param name="catalog">The translation file.</param>
    /// <param name="resources">The TXT tables; their first block gives the keys and the English texts.</param>
    /// <param name="baseFile">The installed <c>lngm.dat</c>, changed in place; null to create a new one, plain, with
    /// CR LF line ends and the <c>LANGID</c> of the file's language.</param>
    /// <param name="source">The file's name, for error messages.</param>
    /// <returns>The <c>lngm.dat</c> and what changed.</returns>
    /// <exception cref="InvalidDataException">The file is not an <c>lngm</c> translation, names an unknown key, was
    /// exported from other English texts, has a text the game cannot store, or translates nothing while there is no
    /// <c>lngm.dat</c>. The message lists every problem.</exception>
    public static (TabFile File, TextImportReport Report) Import(
        PoCatalog catalog, IReadOnlyList<TxtResource> resources, TabFile? baseFile, string source)
    {
        string kind = TranslationFile.GetKind(catalog, source);
        if (kind != Kind)
        {
            throw new InvalidDataException($"{source}: a '{kind}' translation file, not '{Kind}'.");
        }

        OrderedDictionary<string, List<(string Reference, byte[] Default)>> keys = CollectKeys(resources);
        TabFile file = baseFile ?? new TabFile(TabDialect.Config);
        var problems = new List<string>();
        var updates = new List<(string Key, byte[] Value)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int unchanged = 0, untranslated = 0, fuzzy = 0;
        foreach (PoEntry entry in catalog.Entries)
        {
            string context = entry.Context ?? $"msgid \"{entry.Id}\"";
            if (entry.Context is null || !keys.TryGetValue(entry.Context, out List<(string, byte[] Default)>? uses))
            {
                problems.Add($"{context}: not a key of the TXT tables.");
                continue;
            }

            if (!TabFile.CanStoreKey(entry.Context))
            {
                problems.Add($"{context}: the key cannot be written to lngm.dat.");
                continue;
            }

            if (!seen.Add(entry.Context))
            {
                problems.Add($"{context}: listed twice.");
                continue;
            }

            if (entry.Id != Windows1252.Decode(uses[0].Default))
            {
                problems.Add($"{context}: the English text differs from the game's; export the file again.");
                continue;
            }

            if (entry.IsFuzzy || entry.Translation.Length == 0)
            {
                fuzzy += entry.IsFuzzy ? 1 : 0;
                untranslated += entry.IsFuzzy ? 0 : 1;
                continue;
            }

            byte[]? value = TranslationFile.Encode(entry.Translation, context, problems);
            if (value is null)
            {
                continue;
            }

            byte[]? stored = file.Find(entry.Context);
            if (stored is not null && stored.AsSpan().SequenceEqual(value))
            {
                unchanged++;
                continue;
            }

            updates.Add((entry.Context, value));
        }

        TranslationFile.ThrowIfAny(problems, source);
        if (baseFile is null)
        {
            if (updates.Count == 0)
            {
                throw new InvalidDataException($"{source}: no translated message; no lngm.dat to write.");
            }

            string? langId = TextLanguage.FromCode(catalog.GetHeader("Language") ?? "")?.LangId;
            if (langId is not null)
            {
                file.SetValue(LangIdKey, Windows1252.TryEncode(langId, out byte[]? id, out _) ? id! : []);
            }
        }

        foreach ((string key, byte[] value) in updates)
        {
            file.SetValue(key, value);
        }

        return (file, new TextImportReport(updates.Count, unchanged, untranslated, fuzzy));
    }

    private static OrderedDictionary<string, List<(string Reference, byte[] Default)>> CollectKeys(
        IReadOnlyList<TxtResource> resources)
    {
        var keys = new OrderedDictionary<string, List<(string, byte[])>>(StringComparer.Ordinal);
        foreach (TxtResource resource in resources)
        {
            IReadOnlyList<TextString> english = resource.Table.Blocks[0];
            for (int i = 0; i < english.Count; i++)
            {
                KeyedText text = KeyedText.Parse(english[i].Text);
                if (text.Key is null)
                {
                    continue;
                }

                if (!keys.TryGetValue(text.Key, out List<(string, byte[])>? uses))
                {
                    uses = [];
                    keys.Add(text.Key, uses);
                }

                uses.Add(($"{resource.Name}#{i}", text.Default));
            }
        }

        return keys;
    }
}
