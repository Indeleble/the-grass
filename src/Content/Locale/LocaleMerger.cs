using System;
using System.Collections.Generic;

namespace TheGrass.Content.Locale;

/// <summary>Finds the languages of every layer and merges them by (language, key); the last layer wins (ADR-0027 D8).</summary>
public static class LocaleMerger
{
    public static LocaleSet Merge(IReadOnlyList<LocaleLayer> layers) => throw new NotImplementedException();
}
