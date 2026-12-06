using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>The order in which languages are tried for a key: the language, its fallbacks, then English.</summary>
public static class LanguageChain
{
    // ADR-0027 D3: English is the original text and the last fallback of every language.
    public const string English = "en";

    public static IReadOnlyList<string> Resolve(string language, IReadOnlyDictionary<string, LanguageMetadata> metadata)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(metadata);

        var chain = new List<string>();
        for (var current = language; current is not null && !chain.Contains(current); current = FallbackOf(current, metadata))
        {
            chain.Add(current);
        }

        if (!chain.Contains(English))
        {
            chain.Add(English);
        }

        return chain;
    }

    private static string? FallbackOf(string language, IReadOnlyDictionary<string, LanguageMetadata> metadata) =>
        metadata.TryGetValue(language, out var found) ? found.Fallback : null;
}
