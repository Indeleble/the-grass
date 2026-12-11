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

    [Fact]
    public void Ca10_ADiscardedEntry_ShowsTheEarlierText()
    {
        var game = Load("wrong_meaning");
        game.Catalogue.SelectLanguage("es");

        Assert.Equal("1 pieza", game.Catalogue.Format(Pieces, TextArguments.Of(("count", 1))));
        Assert.Equal("Leña agotada", game.Catalogue.Format(Exhausted, Firewood()));
    }

    [Fact]
    public void AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame()
    {
        var game = Load("english_rewrite");

        Assert.False(game.BlocksStartup);
    }

    [Fact]
    public void AnEnglishRewriteWithoutASlot_IsDiscardedAndOnlyTheModIsBlamed()
    {
        var game = Load("english_rewrite");

        var error = Assert.Single(Section(game, "english_rewrite").Errors);

        Assert.Equal("alerts.stock.empty", error.Key);
        Assert.EndsWith("rewrite.po", error.File, StringComparison.Ordinal);
        Assert.True(error.Line > 0);
        Assert.All(game.Diagnostics, diagnostic => Assert.Equal("mod:english_rewrite", diagnostic.Origin));
        Assert.Equal("Firewood exhausted", game.Catalogue.Format(Exhausted, Firewood()));
    }

    [Fact]
    public void AnEnglishRewriteWithAParameterTheGameDoesNotDeliver_IsDiscarded()
    {
        using var mods = new TemporaryMods();
        var ghost = mods.Add("ghost", "en", ("alerts.stock.empty", "{resource} {ghost}"));

        var game = Load(ghost);

        Assert.Equal("alerts.stock.empty", Assert.Single(Section(game, "ghost").Errors).Key);
        Assert.Equal("Firewood exhausted", game.Catalogue.Format(Exhausted, Firewood()));
        Assert.False(game.BlocksStartup);
    }

    // A key only mods have has no game text to be compared with, so one English rewrite never discards another.
    [Fact]
    public void TwoModsRewritingAnEnglishKeyOfTheirOwn_AreNotComparedWithEachOther()
    {
        using var mods = new TemporaryMods();
        var first = mods.Add("first", "en", ("ui.mod.greeting", "Hello {name}"));
        var second = mods.Add("second", "en", ("ui.mod.greeting", "Hello"));

        var game = Load(first, second);

        Assert.Empty(game.Report.Mods);
        Assert.Equal("Hello", game.Catalogue.Text(Key("ui.mod.greeting")));
    }

    [Theory]
    [InlineData("{count, number} fichas", "{count, plural, one {rota}}", "1 fichas")]
    [InlineData("{count} {ghost}", "{count, plural, one {rota}}", "1 pieza")]
    public void ADiscardedEntryOfTheLastMod_ShowsTheEarlierModAndThenTheBaseGame(string earlier, string last, string expected)
    {
        using var mods = new TemporaryMods();
        var first = mods.Add("first", "es", ("ui.stock.count", earlier));
        var second = mods.Add("second", "es", ("ui.stock.count", last));

        var game = Load(first, second);
        game.Catalogue.SelectLanguage("es");

        Assert.Equal(expected, game.Catalogue.Format(Pieces, TextArguments.Of(("count", 1))));
        Assert.Equal("ui.stock.count", Assert.Single(Section(game, "second").Errors).Key);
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

        Assert.Equal("[[resources.peat.name]] exhausted", game.Catalogue.Format(Exhausted, peat));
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

    [Fact]
    public void CaT024_1_AModThatRemovesTheGendersOfABaseLanguage_IsDiscardedAndOnlyTheModIsListed()
    {
        var game = Load("genders_none");
        game.Catalogue.SelectLanguage("es");

        Assert.False(game.BlocksStartup);
        Assert.Equal(["masculine", "feminine"], Language(game, "es").Genders);
        var error = Assert.Single(Section(game, "genders_none").Errors);
        Assert.Equal("InvalidGenders", error.Kind);
        Assert.Equal("language.genders", error.Key);
        Assert.EndsWith("language.po", error.File, StringComparison.Ordinal);
        Assert.True(error.Line > 0);
        Assert.All(game.Diagnostics, diagnostic => Assert.Equal("mod:genders_none", diagnostic.Origin));
        Assert.Equal("Leña agotada", game.Catalogue.Format(Exhausted, Firewood()));
    }

    [Fact]
    public void CaT024_1_AModThatAddsGendersToABaseLanguageWithoutThem_IsDiscarded()
    {
        using var mods = new TemporaryMods();
        var gendered = mods.Add("gendered", "en", ("language.genders", "masculine feminine"));

        var game = Load(gendered);

        Assert.False(game.BlocksStartup);
        Assert.Equal(["none"], Language(game, "en").Genders);
        Assert.Equal("language.genders", Assert.Single(Section(game, "gendered").Errors).Key);
    }

    [Fact]
    public void CaT024_2_AModWithAnInvalidSeparator_LosesItAndTheBaseLanguageStaysWhole()
    {
        var game = Load("bad_separator");
        game.Catalogue.SelectLanguage("es");

        Assert.False(game.BlocksStartup);
        Assert.Equal('.', Language(game, "es").DecimalSeparator);
        Assert.Equal("Jugar", game.Catalogue.Text(Play));
        var error = Assert.Single(Section(game, "bad_separator").Errors);
        Assert.Equal("InvalidDecimalSeparator", error.Kind);
        Assert.Equal("language.decimal_separator", error.Key);
        Assert.True(error.Line > 0);
    }

    [Theory]
    [InlineData("language.group_separator", "ab", "InvalidGroupSeparator")]
    [InlineData("language.decimal_separator", ",", "EqualSeparators")]
    [InlineData("language.group_separator", ".", "EqualSeparators")]
    [InlineData("language.plural_categories", "other", "InvalidPluralCategories")]
    [InlineData("language.name", " ", "MissingName")]
    [InlineData("language.genders", "feminine", "InvalidGenders")]
    [InlineData("language.genders", "Neuter!", "InvalidGenders")]
    public void CaT024_2_AnyWrongMetadataOfAMod_LeavesTheOneOfTheBaseGame(string key, string value, string kind)
    {
        using var mods = new TemporaryMods();
        var wrong = mods.Add("wrong", "es", (key, value));

        var game = Load(wrong);

        Assert.False(game.BlocksStartup);
        var spanish = Language(game, "es");
        Assert.Equal("Español", spanish.Name);
        Assert.Equal('.', spanish.DecimalSeparator);
        Assert.Equal(',', spanish.GroupSeparator);
        Assert.Equal(["masculine", "feminine"], spanish.Genders);
        Assert.Equal(["one", "other"], spanish.PluralCategories);
        var error = Assert.Single(Section(game, "wrong").Errors);
        Assert.Equal(kind, error.Kind);
        Assert.Equal(key, error.Key);
    }

    [Fact]
    public void CaT024_2_AWrongValueOfALaterMod_KeepsTheValidOneOfTheEarlierMod()
    {
        using var mods = new TemporaryMods();
        var first = mods.Add("first", "es", ("language.name", "Castellano"));
        var second = mods.Add("second", "es", ("language.name", " "));

        var game = Load(first, second);

        Assert.Equal("Castellano", Language(game, "es").Name);
        Assert.Equal("mod:second", Assert.Single(game.Report.Mods).Origin);
    }

    [Fact]
    public void CaT024_2_AModThatDropsAPluralCategoryOfTheBaseGame_IsDiscarded()
    {
        var result = ValidateMetadata(
            [("language.plural_categories", "one many other")],
            [("language.plural_categories", "one other")]);

        Assert.False(result.BlocksStartup);
        Assert.Equal(["one", "many", "other"], result.Languages.Single(language => language.Code == "es").PluralCategories);
        Assert.Equal(TextDiagnosticKind.InvalidPluralCategories, Assert.Single(result.Diagnostics).Kind);
    }

    [Fact]
    public void AWrongValueOfTheBaseGame_StillBlocksUnderAValidOneOfAMod()
    {
        var result = ValidateMetadata(
            [("language.plural_categories", "lots")],
            [("language.plural_categories", "one other")]);

        Assert.True(result.BlocksStartup);
        Assert.Equal("base", Assert.Single(result.Diagnostics).Origin);
    }

    [Theory]
    [InlineData("zz", TextDiagnosticKind.FallbackNotInstalled)]
    [InlineData(" ", TextDiagnosticKind.EmptyFallback)]
    [InlineData("es", TextDiagnosticKind.FallbackCycle)]
    public void CaT024_2_AWrongFallbackOfAMod_LeavesTheFallbackOfTheBaseGame(string fallback, TextDiagnosticKind kind)
    {
        var result = ValidateMetadata([("language.fallback", "en")], [("language.fallback", fallback)]);

        Assert.False(result.BlocksStartup);
        Assert.Equal("en", result.Languages.Single(language => language.Code == "es").Fallback);
        Assert.Equal(kind, Assert.Single(result.Diagnostics).Kind);
    }

    // Giving 'a' its fallback of the game back closes 'a -> b -> d -> a', which has to be broken too.
    [Fact]
    public void CaT024_2_ARestoredFallbackThatClosesAnotherModCycle_LeavesNoCycle()
    {
        static IReadOnlyList<TextEntry> Layered(string code, params (string Origin, string? Fallback)[] layers) =>
        [
            new("language.name", code, layers[0].Origin, code + "/language.po", 1),
            new("language.genders", "none", layers[0].Origin, code + "/language.po", 2),
            new("language.plural_categories", "one other", layers[0].Origin, code + "/language.po", 3),
            new("language.decimal_separator", ".", layers[0].Origin, code + "/language.po", 4),
            new("language.group_separator", ",", layers[0].Origin, code + "/language.po", 5),
            .. layers.Where(layer => layer.Fallback is not null)
                .Select(layer => new TextEntry("language.fallback", layer.Fallback!, layer.Origin, code + "/language.po", 6)),
        ];

        var result = new LanguageMetadataValidator("base").Validate(new Dictionary<string, IReadOnlyList<TextEntry>>
        {
            ["a"] = Layered("a", ("base", "b"), ("mod:m", "e")),
            ["b"] = Layered("b", ("base", null), ("mod:m", "d")),
            ["d"] = Layered("d", ("mod:m", "a")),
            ["e"] = Layered("e", ("mod:m", "a")),
        });

        Assert.False(result.BlocksStartup);
        Assert.Equal(["b", null, null, null], result.Languages.Select(language => language.Fallback));
    }

    [Fact]
    public void CaT024_3_ANewLanguageWithWrongMetadata_IsTheOnlyOneLost()
    {
        var game = Load("broken_language", "alpha");

        Assert.False(game.BlocksStartup);
        Assert.Equal(["ca", "en", "es"], game.Languages.Select(language => language.Code));
        var section = Assert.Single(game.Report.Mods);
        Assert.Equal("mod:broken_language", section.Origin);
        Assert.Equal("InvalidDecimalSeparator", Assert.Single(section.Errors).Kind);
    }

    [Fact]
    public void CaT024_4_ValidMetadataOfAMod_IsAppliedAsBefore()
    {
        using var mods = new TemporaryMods();
        var valid = mods.Add(
            "valid",
            "es",
            ("language.decimal_separator", ","),
            ("language.group_separator", "."),
            ("language.genders", "masculine feminine neuter"));

        var game = Load(valid);

        var spanish = Language(game, "es");
        Assert.Equal(',', spanish.DecimalSeparator);
        Assert.Equal('.', spanish.GroupSeparator);
        Assert.Equal(["masculine", "feminine", "neuter"], spanish.Genders);
        Assert.Empty(game.Report.Mods);
    }

    [Fact]
    public void CaT024_5_WithoutMods_TheMetadataAndTextsAreTheOnesOfTheGame()
    {
        var game = Load(Array.Empty<string>());
        game.Catalogue.SelectLanguage("es");

        Assert.Empty(game.Diagnostics);
        Assert.Equal(["en", "es"], game.Languages.Select(language => language.Code));
        Assert.Equal(["masculine", "feminine"], Language(game, "es").Genders);
        Assert.Equal("Jugar", game.Catalogue.Text(Play));
        Assert.Equal("Leña agotada", game.Catalogue.Format(Exhausted, Firewood()));
    }

    private static LanguageMetadata Language(Loaded game, string code) =>
        Assert.Single(game.Languages, language => language.Code == code);

    // Metadata a fixture cannot give: the base game of the fixtures has no fallback and no optional plural category.
    private static LanguageMetadataResult ValidateMetadata((string Key, string Text)[] game, (string Key, string Text)[] mod)
    {
        static IEnumerable<TextEntry> Entries(string origin, string code, IEnumerable<(string Key, string Text)> values) =>
            values.Select((value, line) => new TextEntry(value.Key, value.Text, origin, code + "/language.po", line + 1));

        static IEnumerable<(string Key, string Text)> Complete(string name) =>
        [
            ("language.name", name),
            ("language.genders", "none"),
            ("language.plural_categories", "one other"),
            ("language.decimal_separator", "."),
            ("language.group_separator", ","),
        ];

        return new LanguageMetadataValidator("base").Validate(new Dictionary<string, IReadOnlyList<TextEntry>>
        {
            ["en"] = [.. Entries("base", "en", Complete("English"))],
            ["es"] = [.. Entries("base", "es", Complete("Español").Concat(game)), .. Entries("mod:extra", "es", mod)],
        });
    }

    private static TextKey Key(string value) =>
        TextKey.TryCreate(value, out var key) ? key : throw new ArgumentException($"Invalid key '{value}'.", nameof(value));

    private static TextArguments Firewood() => TextArguments.Of(("resource", new ContentArgument("resources", "firewood")));

    private static ModTextSection Section(Loaded game, string mod) =>
        Assert.Single(game.Report.Mods, section => section.Origin == "mod:" + mod);

    private static Loaded Load(params string[] mods) => Load(mods.Select(Layer).ToArray());

    // The same steps the game layer follows: it is the only one that sees both Content and Presentation.
    private static Loaded Load(params LocaleLayer[] mods)
    {
        const string baseOrigin = "base";
        var layers = mods.Prepend(Layer("_base")).ToList();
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
            new TextCatalogue(meaning.Accepted, metadata.Languages),
            metadata.Languages,
            report,
            metadata.BlocksStartup || meaning.BlocksStartup,
            [.. metadata.Diagnostics, .. meaning.Diagnostics]);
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
        bool BlocksStartup,
        IReadOnlyList<TextDiagnostic> Diagnostics);

    // Mods written for one test, for the combinations the shared fixtures do not have.
    private sealed class TemporaryMods : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "mod-texts-" + Guid.NewGuid().ToString("N"));

        public LocaleLayer Add(string name, string language, params (string Key, string Text)[] entries)
        {
            var locale = Path.Combine(_root, name);
            var folder = Directory.CreateDirectory(Path.Combine(locale, language)).FullName;
            var header = $"msgid \"\"\nmsgstr \"\"\n\"Language: {language}\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n";
            var body = string.Concat(entries.Select(entry => $"msgid \"{entry.Key}\"\nmsgstr \"{entry.Text}\"\n\n"));
            File.WriteAllText(Path.Combine(folder, "texts.po"), header + body);
            return new LocaleLayer("mod:" + name, locale);
        }

        public void Dispose() => Directory.Delete(_root, recursive: true);
    }
}
