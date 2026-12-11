using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>The engine writes 'pt_BR' where .NET and the catalogue write 'pt-BR' (ADR-0027, notes of 2026-12-06).</summary>
public static class EngineLocaleCode
{
    public static string ToEngine(string language) => FromEngine(language).Replace('-', '_');

    /// <exception cref="System.ArgumentException">The value is not a language code.</exception>
    public static string FromEngine(string locale) => new LanguageCode(locale).Value;
}
