using System.Collections.Generic;

namespace TheGrass.Content.Locale;

/// <summary>What one PO file gave: translated entries, untranslated ones and every form error found.</summary>
/// <param name="Translated">Entries with a non-empty 'msgstr' that are not marked '#, fuzzy'.</param>
/// <param name="Untranslated">Entries with an empty 'msgstr' or marked '#, fuzzy': they replace nothing when layers merge.</param>
/// <param name="Errors">Form errors; reading never stops at the first one.</param>
public sealed record PoReadResult(
    IReadOnlyList<PoEntry> Translated,
    IReadOnlyList<PoEntry> Untranslated,
    IReadOnlyList<ContentError> Errors)
{
    public bool HasErrors => Errors.Count > 0;
}
