using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>Holds one engine translation per language (ADR-0027 D6).</summary>
public sealed class EngineTranslationSink
{
    private readonly Dictionary<string, Translation> _delivered = new(StringComparer.Ordinal);

    public void Deliver(string language, IReadOnlyDictionary<TextKey, string> texts)
    {
        var locale = EngineLocaleCode.ToEngine(language);
        var translation = new Translation { Locale = locale };
        foreach (var (key, text) in texts)
        {
            translation.AddMessage(key.Value, text);
        }

        // The engine uses the first translation added for a language: the old one has to go, not be covered.
        if (_delivered.Remove(locale, out var previous))
        {
            TranslationServer.RemoveTranslation(previous);
        }

        TranslationServer.AddTranslation(translation);
        _delivered[locale] = translation;
    }
}
