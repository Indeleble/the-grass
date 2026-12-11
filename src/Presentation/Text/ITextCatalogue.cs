using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>Resolves texts by key with the fallback chain active language, its fallback, then English (ADR-0027 D3).</summary>
public interface ITextCatalogue
{
    string Language { get; }

    /// <summary>
    /// Raised after <see cref="Language"/> has changed: view models recompose their texts then. A subscriber
    /// that throws does not keep the others from hearing it.
    /// </summary>
    event Action? LanguageChanged;

    void SelectLanguage(string language);

    string Text(TextKey key);

    string Format(TextKey key, TextArguments arguments);

    IReadOnlyDictionary<TextKey, string> StaticTexts(string language);
}
