using System;
using System.Collections.Generic;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>Copies the entries of <c>Content</c> into those of <c>Presentation</c>, which cannot reference it (ADR-0027 D7).</summary>
public static class PoEntryMapper
{
    public static IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> ToTextEntries(LocaleSet set) =>
        throw new NotImplementedException();
}
