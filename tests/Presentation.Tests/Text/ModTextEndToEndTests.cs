using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>The whole walk with test mods: Content reads and merges, Presentation validates, composes and reports.</summary>
public class ModTextEndToEndTests
{
    private static readonly TextKey Play = Key("ui.menu.play.button");
    private static readonly TextKey Quit = Key("ui.menu.quit.button");
    private static readonly TextKey Exhausted = Key("alerts.stock.empty");
    private static readonly TextKey Pieces = Key("ui.stock.count");

    [Theory]
    [InlineData("alpha", "beta", "Beta")]
    [InlineData("beta", "alpha", "Alpha")]
    public void Ca08_TwoModsWithTheSameLanguage_TheLastOneWins(string first, string second, string winner)
    {
        var game = Load(first, second);

        game.Catalogue.SelectLanguage("ca");

        Assert.Equal(winner, game.Catalogue.Text(Play));
        Assert.Equal("Surt (alpha)", game.Catalogue.Text(Quit));
    }

    [Fact]
    public void Ca08_ThreeMods_AFuzzyOrEmptyEntryOfTheLastOneReplacesNothing()
    {
        var game = Load("alpha", "beta", "blank");

        game.Catalogue.SelectLanguage("ca");

        Assert.Equal("Beta", game.Catalogue.Text(Play));
        Assert.Equal("Surt (alpha)", game.Catalogue.Text(Quit));
        Assert.Empty(game.Report.Mods);
    }

    [Fact]
    public void Ca09_ARenameWithoutGender_KeepsTheEarlierGenderAndIsReported()
    {
        var game = Load("rename");
        game.Catalogue.SelectLanguage("es");

        var phrase = game.Catalogue.Format(Exhausted, Firewood());

        Assert.Equal("Tronco agotada", phrase);
        var warning = Assert.Single(Section(game, "rename").Warnings);
        Assert.Equal("InheritedGender", warning.Kind);
        Assert.Equal("resources.firewood.name", warning.Key);
        Assert.EndsWith("names.po", warning.File, StringComparison.Ordinal);
        Assert.Empty(Section(game, "rename").Errors);
    }

    [Fact]
    public void Ca10_AnEntryWithAWrongMeaning_IsDiscardedAndListedWithFileLineAndKey()
    {
        var game = Load("wrong_meaning");
        game.Catalogue.SelectLanguage("es");

        var errors = Section(game, "wrong_meaning").Errors;

        Assert.Equal(["alerts.stock.empty", "ui.stock.count"], errors.Select(error => error.Key).Order(StringComparer.Ordinal));
        Assert.All(errors, error => Assert.EndsWith("entries.po", error.File, StringComparison.Ordinal));
        Assert.All(errors, error => Assert.True(error.Line > 0));
        Assert.DoesNotContain("{", game.Catalogue.Format(Pieces, TextArguments.Of(("count", 1))), StringComparison.Ordinal);
        Assert.DoesNotContain("fantasma", game.Catalogue.Format(Exhausted, Firewood()), StringComparison.Ordinal);
        Assert.Equal("Jugar ya", game.Catalogue.Text(Play));
    }

    [Fact(Skip = "TD-135: LocaleMerger keeps only the winning entry, so the replaced text is lost (src/Content, outside story 016).")]
    public void Ca10_ADiscardedEntry_ShowsTheEarlierText()
    {
        var game = Load("wrong_meaning");
        game.Catalogue.SelectLanguage("es");

        Assert.Equal("1 pieza", game.Catalogue.Format(Pieces, TextArguments.Of(("count", 1))));
        Assert.Equal("Leña agotada", game.Catalogue.Format(Exhausted, Firewood()));
    }

    [Fact(Skip = "Known bug: EntryValidator takes the merged 'en' as reference, so the base 'es' entry gets blamed and blocks start-up (outside story 016).")]
    public void AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame()
    {
        var game = Load("english_rewrite");

        Assert.False(game.BlocksStartup);
    }

    [Fact]
    public void Ca10_AMalformedFile_LeavesTheWholeModOutAndTheBaseGameIntact()
    {
        var game = Load("malformed");
        game.Catalogue.SelectLanguage("es");

        Assert.Equal("Jugar", game.Catalogue.Text(Play));
        var error = Assert.Single(Section(game, "malformed").Errors);
        Assert.Equal("FormError", error.Kind);
        Assert.EndsWith("bad.po", error.File, StringComparison.Ordinal);
        Assert.False(game.BlocksStartup);
    }

    [Fact]
    public void Ca33_AModThatClosesAFallbackCycle_LosesItsFallbackAndTheBaseLanguagesStay()
    {
        var game = Load("cycle");

        Assert.Equal(["en", "es", "gl"], game.Languages.Select(language => language.Code));
        Assert.All(game.Languages, language => Assert.Null(language.Fallback));
        var errors = Section(game, "cycle").Errors;
        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal("FallbackCycle", error.Kind));
        Assert.Contains("es -> gl -> es", errors[0].Detail, StringComparison.Ordinal);
        Assert.False(game.BlocksStartup);
        game.Catalogue.SelectLanguage("es");
        Assert.Equal("Jugar", game.Catalogue.Text(Play));
    }

    [Fact]
    public void ALanguageWithoutName_IsNotOfferedAndIsReported()
    {
        var game = Load("nameless");

        Assert.DoesNotContain(game.Languages, language => language.Code == "eu");
        var error = Assert.Single(Section(game, "nameless").Errors);
        Assert.Equal("MissingName", error.Kind);
    }

    [Fact]
    public void ContentOfAModNamedOnlyInSpanish_LoadsAndShowsTheMarkedKeyWithAWarning()
    {
        var game = Load("peat");
        var peat = TextArguments.Of(("resource", new ContentArgument("resources", "peat")));

        Assert.Equal("⟦resources.peat.name⟧ exhausted", game.Catalogue.Format(Exhausted, peat));
        game.Catalogue.SelectLanguage("es");
        Assert.Equal("Turba agotada", game.Catalogue.Format(Exhausted, peat));
        var section = Section(game, "peat");
        Assert.Empty(section.Errors);
        Assert.Equal("MissingEnglishName", Assert.Single(section.Warnings).Kind);
    }

    [Fact]
    public void SeveralMods_AreReportedInLoadOrderAndTheCleanOnesDoNotAppear()
    {
        var game = Load("peat", "alpha", "rename", "malformed");

        Assert.Equal(["mod:peat", "mod:rename", "mod:malformed"], game.Report.Mods.Select(mod => mod.Origin));
    }

    // The mod fingerprint walks the 'data' folder of the mod (ADR-0021 D9), so its PO files must be inside it.
    [Fact]
    public void ThePoFilesOfAMod_AreInsideItsDataFolder()
    {
        var data = Path.Combine(ModFolder("rename"), "data") + Path.DirectorySeparatorChar;
        var set = LocaleMerger.Merge([Layer("_base"), Layer("rename")]);

        var own = set.Languages.Values.SelectMany(entries => entries).Where(entry => entry.Origin == "mod:rename").ToList();

        Assert.NotEmpty(own);
        Assert.All(own, entry => Assert.StartsWith(data, entry.File, StringComparison.Ordinal));
    }

    private static TextKey Key(string value) =>
        TextKey.TryCreate(value, out var key) ? key : throw new ArgumentException($"Invalid key '{value}'.", nameof(value));

    private static TextArguments Firewood() => TextArguments.Of(("resource", new ContentArgument("resources", "firewood")));

    private static ModTextSection Section(Loaded game, string mod) =>
        Assert.Single(game.Report.Mods, section => section.Origin == "mod:" + mod);

    // The same steps the game layer follows: it is the only one that sees both Content and Presentation.
    private static Loaded Load(params string[] mods)
    {
        const string baseOrigin = "base";
        var layers = mods.Select(Layer).Prepend(Layer("_base")).ToList();
        var set = LocaleMerger.Merge(layers);
        var entries = set.Languages.ToDictionary(
            language => language.Key,
            language => (IReadOnlyList<TextEntry>)language.Value
                .Select(entry => new TextEntry(entry.Key, entry.Text, entry.Origin, entry.File, entry.Line))
                .ToList(),
            StringComparer.Ordinal);
        var metadata = new LanguageMetadataValidator(baseOrigin).Validate(entries);
        var signatures = new Dictionary<string, IReadOnlyDictionary<string, ParameterKind>>
        {
            [Exhausted.Value] = new Dictionary<string, ParameterKind> { ["resource"] = ParameterKind.Content },
        };
        var meaning = new EntryValidator(baseOrigin, signatures).Validate(entries, metadata.Languages);
        var report = new ModTextReportBuilder(baseOrigin, layers.Select(layer => layer.Origin).ToList())
            .Add(set.Notices.Select(Issue))
            .Add(metadata.Diagnostics)
            .Add(meaning.Diagnostics)
            .Build();

        return new Loaded(
            new TextCatalogue(entries, metadata.Languages, meaning.Discarded),
            metadata.Languages,
            report,
            metadata.BlocksStartup || meaning.BlocksStartup);
    }

    private static ModTextIssue Issue(LocaleNotice notice) => new(
        notice.Origin,
        notice.IsError ? TextSeverity.Error : TextSeverity.Warning,
        notice.Kind.ToString(),
        notice.Detail.File,
        notice.Detail.Line ?? 0,
        notice.Detail.Key,
        notice.Detail.Reason);

    private static LocaleLayer Layer(string name) =>
        new(name == "_base" ? "base" : "mod:" + name, Path.Combine(ModFolder(name), "data", "locale"));

    private static string ModFolder(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent;
        }

        var root = directory?.FullName ?? throw new InvalidOperationException("TheGrass.sln not found above the test binaries.");
        var folder = Path.Combine(root, "tests", "Presentation.Tests", "Text", "Fixtures", "mods", name);
        return Directory.Exists(folder) ? folder : throw new DirectoryNotFoundException(folder);
    }

    private sealed record Loaded(
        TextCatalogue Catalogue,
        IReadOnlyList<LanguageMetadata> Languages,
        ModTextReport Report,
        bool BlocksStartup);
}
