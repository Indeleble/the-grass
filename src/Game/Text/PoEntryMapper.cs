using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>Copies the entries of <c>Content</c> into those of <c>Presentation</c>, which cannot reference it (ADR-0027 D7).</summary>
public static class PoEntryMapper
{
    public static IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> ToTextEntries(LocaleSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return set.Languages.ToDictionary(
            language => language.Key,
            language => (IReadOnlyList<TextEntry>)language.Value
                .Select(entry => new TextEntry(entry.Key, entry.Text, entry.Origin, entry.File, entry.Line))
                .ToArray(),
            StringComparer.Ordinal);
    }
}
