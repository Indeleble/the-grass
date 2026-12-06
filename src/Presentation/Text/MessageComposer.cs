using System;
using System.Collections.Generic;
using System.Globalization;
using Jeffijoe.MessageFormat;

namespace TheGrass.Presentation.Text;

/// <summary>Composes a validated pattern with its arguments and an explicit culture. Called from the presentation thread only.</summary>
public sealed class MessageComposer
{
    // One formatter with its cache; the static MessageFormatter.Format is forbidden (ADR-0027 notes of 2026-12-06).
    private readonly MessageFormatter _formatter = new(useCache: true);

    public bool TryCompose(string pattern, TextArguments arguments, CultureInfo culture, out string text, out string error)
    {
        _ = (_formatter, pattern, arguments, culture, text: string.Empty, error: string.Empty);
        throw new NotImplementedException();
    }

    /// <summary>The plural categories the declared <paramref name="language"/> lists but the library cannot produce for <paramref name="culture"/>.</summary>
    public IReadOnlyList<string> UnproducibleCategories(LanguageMetadata language, CultureInfo culture)
    {
        _ = (_formatter, language, culture);
        throw new NotImplementedException();
    }
}
