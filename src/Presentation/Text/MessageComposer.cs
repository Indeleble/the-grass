using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jeffijoe.MessageFormat;
using Jeffijoe.MessageFormat.Formatting;

namespace TheGrass.Presentation.Text;

/// <summary>Composes a validated pattern with its arguments and an explicit culture. Called from the presentation thread only.</summary>
public sealed class MessageComposer
{
    private const string CategoryProbe =
        "{n, plural, zero {zero} one {one} two {two} few {few} many {many} other {other}}";

    // Technical values: whole numbers that cover the CLDR rules of the languages we know (one, few and many of
    // several families, and the millions of es and pt).
    private static readonly int[] ProbeNumbers =
        [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 20, 21, 22, 25, 100, 101, 102, 1000, 1000000, 2000000];

    // One formatter with its cache; the static MessageFormatter.Format is forbidden (ADR-0027 notes of 2026-12-06).
    private readonly MessageFormatter _formatter = new(useCache: true);

    public bool TryCompose(string pattern, TextArguments arguments, CultureInfo culture, out string text, out string error)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(culture);

        // The library's exceptions do not share a base: every one of them is caught (hierarchy fixed by MessageFormatExceptionsTests).
        try
        {
            text = _formatter.FormatMessage(pattern, arguments.ToFormatterArguments(), culture);
            error = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is MessageFormatterException or FormatterNotFoundException or ArgumentException or FormatException)
        {
            text = string.Empty;
            error = exception.Message;
            return false;
        }
    }

    /// <summary>The plural categories the declared <paramref name="language"/> lists but the library cannot produce for <paramref name="culture"/>.</summary>
    public IReadOnlyList<string> UnproducibleCategories(LanguageMetadata language, CultureInfo culture)
    {
        var produced = ProbeNumbers
            .Select(number => TryCompose(CategoryProbe, TextArguments.Of(("n", number)), culture, out var category, out _) ? category : string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        return [.. language.PluralCategories.Where(category => !produced.Contains(category))];
    }
}
