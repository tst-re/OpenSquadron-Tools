using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using OpenSquadron.Core.Formats.Txt;
using OpenSquadron.Core.Text.Po;

namespace OpenSquadron.Core.Text;

/// <summary>
/// Translation files of the TXT tables: one language block of every table, message by message.
/// </summary>
/// <remarks>
/// A message is one string, identified by its table and index (context <c>front_TXT#48</c>): the keys of the
/// first language repeat, so they cannot identify a string. The source text is the English text without its key;
/// the translation is the string of the file's language. Importing an English file keeps the stored key of each
/// string and replaces its default text.
/// </remarks>
public static class TxtTranslation
{
    /// <summary>
    /// The kind of translation file, in the header field <c>X-Osq-Kind</c>.
    /// </summary>
    public const string Kind = "txt";

    /// <summary>
    /// Exports one language of the TXT tables.
    /// </summary>
    /// <param name="resources">The tables.</param>
    /// <param name="language">The language.</param>
    /// <returns>The translation file.</returns>
    /// <exception cref="InvalidDataException">A table has no block for the language.</exception>
    public static PoCatalog Export(IReadOnlyList<TxtResource> resources, TextLanguage language)
    {
        PoCatalog catalog = TranslationFile.Create(Kind, language.Code);
        foreach (TxtResource resource in resources)
        {
            TextTable table = resource.Table;
            if (language.Block >= table.Blocks.Count)
            {
                throw new InvalidDataException($"{resource.Name} has no block for {language.Name}.");
            }

            for (int i = 0; i < table.StringCount; i++)
            {
                KeyedText english = KeyedText.Parse(table.Blocks[0][i].Text);
                var entry = new PoEntry
                {
                    Context = Context(resource.Name, i),
                    Id = Windows1252.Decode(english.Default),
                    Translation = Windows1252.Decode(
                        language.Block == 0 ? english.Default : table.Blocks[language.Block][i].Text),
                };
                if (english.Key is not null)
                {
                    entry.ExtractedComments.Add($"key: {english.Key}");
                }

                if (table.IsSay)
                {
                    entry.ExtractedComments.Add(
                        $"Subtitle: shown in upper case, at most {TextTable.SayBufferSize - 1} bytes.");
                }

                catalog.Entries.Add(entry);
            }
        }

        return catalog;
    }

    /// <summary>
    /// Imports a translation file into the block of its language. Nothing changes when the file has a problem.
    /// </summary>
    /// <param name="catalog">The translation file.</param>
    /// <param name="resources">The tables, changed in place.</param>
    /// <param name="source">The file's name, for error messages.</param>
    /// <returns>What changed.</returns>
    /// <remarks>
    /// Messages of the other known tables (<see cref="TxtResource.Known"/>) that are not in
    /// <paramref name="resources"/> are skipped, so a file exported from all tables can be imported into one.
    /// </remarks>
    /// <exception cref="InvalidDataException">The file is not a TXT translation, names an unknown language or
    /// string, has no message for the tables, was exported from other English texts, or has a text the game
    /// cannot store. The message lists every problem.</exception>
    public static TextImportReport Import(PoCatalog catalog, IReadOnlyList<TxtResource> resources, string source)
    {
        string kind = TranslationFile.GetKind(catalog, source);
        if (kind != Kind)
        {
            throw new InvalidDataException($"{source}: a '{kind}' translation file, not '{Kind}'.");
        }

        string code = catalog.GetHeader("Language") ?? "";
        TextLanguage language = TextLanguage.FromCode(code) ?? throw new InvalidDataException(
            $"{source}: language '{code}' has no block in the TXT tables (blocks: " +
            $"{string.Join(", ", TextLanguage.All.Select(l => l.Code))}); a new language goes into lngm.dat.");

        var problems = new List<string>();
        var updates = new List<(TextTable Table, int Index, byte[] Text)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int unchanged = 0, untranslated = 0, fuzzy = 0, skipped = 0;
        foreach (PoEntry entry in catalog.Entries)
        {
            string context = entry.Context ?? $"msgid \"{entry.Id}\"";
            if (IsOtherKnownTable(entry.Context, resources))
            {
                skipped++;
                continue;
            }

            if (!TryFind(entry.Context, resources, out TextTable? table, out int index))
            {
                problems.Add($"{context}: not a string of the TXT tables.");
                continue;
            }

            if (!seen.Add(entry.Context!))
            {
                problems.Add($"{context}: listed twice.");
                continue;
            }

            if (language.Block >= table.Blocks.Count)
            {
                problems.Add($"{context}: the table has no block for {language.Name}.");
                continue;
            }

            KeyedText english = KeyedText.Parse(table.Blocks[0][index].Text);
            if (entry.Id != Windows1252.Decode(english.Default))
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

            byte[]? text = TranslationFile.Encode(entry.Translation, context, problems);
            if (text is null)
            {
                continue;
            }

            if (language.Block == 0)
            {
                text = [.. english.Prefix, .. text];
            }
            else if (text[0] == (byte)'\\')
            {
                problems.Add($"{context}: a text that starts with a backslash would be read as a key.");
                continue;
            }

            if (table.Blocks[language.Block][index].Text.AsSpan().SequenceEqual(text))
            {
                unchanged++;
                continue;
            }

            updates.Add((table, index, text));
        }

        if (skipped == catalog.Entries.Count)
        {
            problems.Add($"no message for {string.Join(", ", resources.Select(r => r.Name))}.");
        }

        TranslationFile.ThrowIfAny(problems, source);
        foreach ((TextTable table, int index, byte[] text) in updates)
        {
            table.SetText(language.Block, index, text);
        }

        return new TextImportReport(updates.Count, unchanged, untranslated, fuzzy, skipped);
    }

    private static string Context(string table, int index) =>
        string.Create(CultureInfo.InvariantCulture, $"{table}#{index}");

    /// <summary>
    /// Tells whether a context names a string of a known TXT table that is not among the loaded ones: a file
    /// exported from all tables, imported into one table.
    /// </summary>
    private static bool IsOtherKnownTable(string? context, IReadOnlyList<TxtResource> resources)
    {
        int hash = context?.LastIndexOf('#') ?? -1;
        if (hash < 0)
        {
            return false;
        }

        string name = context![..hash];
        return TxtResource.Known.Any(k => k.Name == name) && resources.All(r => r.Name != name);
    }

    private static bool TryFind(
        string? context,
        IReadOnlyList<TxtResource> resources,
        [NotNullWhen(true)] out TextTable? table,
        out int index)
    {
        table = null;
        index = -1;
        int hash = context?.LastIndexOf('#') ?? -1;
        if (hash < 0 ||
            !int.TryParse(context.AsSpan(hash + 1), NumberStyles.None, CultureInfo.InvariantCulture, out index))
        {
            return false;
        }

        string name = context![..hash];
        table = resources.FirstOrDefault(r => r.Name == name)?.Table;
        return table is not null && index < table.StringCount;
    }
}
