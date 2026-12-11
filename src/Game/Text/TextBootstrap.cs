using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>The texts as they stand after start-up.</summary>
/// <param name="Errors">Technical errors that block the start, in English; they never go through the catalogue.</param>
/// <param name="Metadata">The installed languages.</param>
/// <param name="Entries">The accepted entries the catalogue was built from.</param>
/// <param name="Report">What went wrong in the texts of each mod.</param>
public sealed record TextStartup(
    TextCatalogue Catalogue,
    LanguageChooser Chooser,
    IReadOnlyList<LanguageMetadata> Metadata,
    IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> Entries,
    ModTextReport Report,
    IReadOnlyList<string> Errors)
{
    public bool BlocksStartup => Errors.Count > 0;

    /// <summary>The installed languages, by the code the catalogue knows each one by.</summary>
    public IReadOnlyList<string> Languages => [.. Metadata.Select(language => language.Code)];
}

/// <summary>Takes the texts from <c>Content</c> to <c>Presentation</c>. No engine types: tests compile this file.</summary>
public static class TextBootstrap
{
    private const string BaseOrigin = "base";
    private const string MissingEnglish = "base: the base game has no 'en' language in data/locale";
    private const string MissingGlyphKind = "MissingGlyph";
    private const string MissingGlyphDetail = "character without glyph in the game's typeface";

    // [PREGUNTA: aplicada la recomendada] The game has no table of parameter kinds yet and no text uses '_gender' or '_sex'.
    private static readonly Dictionary<string, IReadOnlyDictionary<string, ParameterKind>> Signatures = [];

    /// <summary>The layers in load order: the base game first, then the active mods.</summary>
    public static IReadOnlyList<LocaleLayer> Layers(string gameDataFolder, string modsFolder, IReadOnlyList<string> activeModIds)
    {
        ArgumentNullException.ThrowIfNull(activeModIds);
        return
        [
            new LocaleLayer(BaseOrigin, Path.Combine(gameDataFolder, "locale")),
            .. activeModIds.Select(id => new LocaleLayer("mod:" + id, Path.Combine(modsFolder, id, "data", "locale"))),
        ];
    }

    /// <param name="layers">The first layer is the base game.</param>
    /// <param name="hasGlyph">Says whether the typeface of the game can draw a code point; without it none is checked.</param>
    public static TextStartup Load(
        IReadOnlyList<LocaleLayer> layers,
        ILanguageSettingStore store,
        string? systemLanguage,
        Func<int, bool>? hasGlyph = null)
    {
        ArgumentNullException.ThrowIfNull(layers);

        var baseOrigin = layers[0].Origin;
        var set = LocaleMerger.Merge(layers);
        var entries = PoEntryMapper.ToTextEntries(set);
        var metadata = new LanguageMetadataValidator(baseOrigin).Validate(entries);
        var meaning = new EntryValidator(baseOrigin, Signatures).Validate(entries, metadata.Languages);
        var report = new ModTextReportBuilder(baseOrigin, [.. layers.Select(layer => layer.Origin)])
            .Add(set.Notices.Select(Issue))
            .Add(metadata.Diagnostics)
            .Add(meaning.Diagnostics)
            .Add(hasGlyph is null ? [] : GlyphIssues(meaning.Accepted, hasGlyph))
            .Build();
        var errors = BlockingErrors(baseOrigin, set, metadata, [.. metadata.Diagnostics, .. meaning.Diagnostics]);

        var catalogue = new TextCatalogue(meaning.Accepted, metadata.Languages);
        var chooser = new LanguageChooser(catalogue, store, Installations(layers, entries, metadata.Languages), systemLanguage);
        if (errors.Count == 0)
        {
            chooser.ApplyStartupLanguage();
        }

        return new TextStartup(catalogue, chooser, metadata.Languages, meaning.Accepted, report, errors);
    }

    private static List<string> BlockingErrors(
        string baseOrigin,
        LocaleSet set,
        LanguageMetadataResult metadata,
        IEnumerable<TextDiagnostic> diagnostics)
    {
        List<string> errors =
        [
            .. set.Notices.Where(notice => notice.IsError && notice.Origin == baseOrigin).Select(notice => notice.Detail.ToString()),
            .. diagnostics.Where(diagnostic => diagnostic.BlocksStartup).Select(diagnostic => diagnostic.Describe()),
        ];

        // English is the fallback of every language: without it nothing can be shown.
        if (errors.Count == 0 && metadata.Languages.All(language => language.Code != LanguageChain.English))
        {
            errors.Add(MissingEnglish);
        }

        return errors;
    }

    // A warning, not an error: the text is shown and the mod may bring its own typeface.
    private static IEnumerable<ModTextIssue> GlyphIssues(
        IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages,
        Func<int, bool> hasGlyph) =>
        languages.OrderBy(language => language.Key, StringComparer.Ordinal)
            .SelectMany(language => GlyphCoverageChecker.Missing(language.Value, hasGlyph)
                .Select(missing => new ModTextIssue(
                    missing.Entry.Origin,
                    TextSeverity.Warning,
                    MissingGlyphKind,
                    missing.Entry.File,
                    missing.Entry.Line,
                    missing.Entry.Key,
                    $"{MissingGlyphDetail}: {missing.Describe(language.Key)}")));

    private static ModTextIssue Issue(LocaleNotice notice) => new(
        notice.Origin,
        notice.IsError ? TextSeverity.Error : TextSeverity.Warning,
        notice.Kind.ToString(),
        notice.Detail.File,
        notice.Detail.Line ?? 0,
        notice.Detail.Key,
        notice.Detail.Reason);

    // A language belongs to the first layer that has any of its texts: the selector lists those of the game first.
    private static LanguageInstallation[] Installations(
        IReadOnlyList<LocaleLayer> layers,
        IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> entries,
        IReadOnlyList<LanguageMetadata> languages)
    {
        var positions = layers.Select((layer, position) => (layer.Origin, position))
            .ToDictionary(layer => layer.Origin, layer => layer.position, StringComparer.Ordinal);
        return
        [
            .. languages.Select(language => new LanguageInstallation(
                language,
                entries[language.Code].Min(entry => positions[entry.Origin]))),
        ];
    }
}
