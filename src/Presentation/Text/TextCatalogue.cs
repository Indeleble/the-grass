using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>
/// The texts of every language, validated by the validators. It never reads files and never throws when a text
/// is missing: it answers <c>⟦key⟧</c> and records a diagnostic.
/// </summary>
public sealed class TextCatalogue : ITextCatalogue
{
    public TextCatalogue(
        IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages,
        IReadOnlyList<LanguageMetadata> metadata,
        IReadOnlySet<(string Language, string Key)>? discarded = null)
    {
        _ = (languages, metadata, discarded);
    }

    public string Language => throw new NotImplementedException();

    public IReadOnlyList<TextDiagnostic> Diagnostics => throw new NotImplementedException();

    public void SelectLanguage(string language) => throw new NotImplementedException();

    public string Text(TextKey key) => throw new NotImplementedException();

    public IReadOnlyDictionary<TextKey, string> StaticTexts(string language) => throw new NotImplementedException();
}
