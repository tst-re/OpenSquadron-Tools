namespace OpenSquadron.Core.Text;

/// <summary>
/// What an import of a translation file did.
/// </summary>
/// <param name="Changed">Messages whose translation changed the stored text.</param>
/// <param name="Unchanged">Messages whose translation equals the stored text.</param>
/// <param name="Untranslated">Messages with an empty translation, left as stored.</param>
/// <param name="Fuzzy">Messages marked <c>fuzzy</c>, left as stored.</param>
/// <param name="Skipped">Messages of tables that were not imported into.</param>
public sealed record TextImportReport(int Changed, int Unchanged, int Untranslated, int Fuzzy, int Skipped = 0);
