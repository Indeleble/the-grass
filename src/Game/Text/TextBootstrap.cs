using System;
using System.Collections.Generic;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>The texts as they stand after start-up.</summary>
/// <param name="Errors">Technical errors that block the start, in English; they never go through the catalogue.</param>
/// <param name="Report">What went wrong in the texts of each mod.</param>
public sealed record TextStartup(
    TextCatalogue Catalogue,
    LanguageChooser Chooser,
    ModTextReport Report,
    IReadOnlyList<string> Errors)
{
    public bool BlocksStartup => Errors.Count > 0;
}

/// <summary>Takes the texts from <c>Content</c> to <c>Presentation</c>. No engine types: tests compile this file.</summary>
public static class TextBootstrap
{
    /// <summary>The layers in load order: the base game first, then the active mods.</summary>
    public static IReadOnlyList<LocaleLayer> Layers(string gameDataFolder, string modsFolder, IReadOnlyList<string> activeModIds) =>
        throw new NotImplementedException();

    /// <param name="layers">The first layer is the base game.</param>
    public static TextStartup Load(IReadOnlyList<LocaleLayer> layers, ILanguageSettingStore store, string? systemLanguage) =>
        throw new NotImplementedException();
}
