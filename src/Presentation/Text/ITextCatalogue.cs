using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>Resolves texts by key with the fallback chain active language, its fallback, then English (ADR-0027 D3).</summary>
public interface ITextCatalogue
{
    string Language { get; }

    event Action? LanguageChanged;

    void SelectLanguage(string language);

    string Text(TextKey key);

    string Format(TextKey key, TextArguments arguments);

    IReadOnlyDictionary<TextKey, string> StaticTexts(string language);
}
