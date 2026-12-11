using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content.Locale;
using TheGrass.Game.Text;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>The start-up walk of the texts: folders, <c>Content</c>, <c>Presentation</c> and the chosen language.</summary>
public sealed class TextBootstrapTests : IDisposable
{
    private const string Greeting = "ui.test.greeting";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "text-bootstrap-" + Guid.NewGuid().ToString("N"));
    private readonly Store _store = new();

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Theory]
    [InlineData("es_ES", "es", "Hola")]
    [InlineData("fr_FR", "en", "Hello")]
    public void Ca03_TheCatalogueIsReadyWithTheLanguageOfTheSystem(string system, string expected, string greeting)
    {
        var startup = Load(system, BaseGame());

        Assert.False(startup.BlocksStartup);
        Assert.Equal(expected, startup.Catalogue.Language);
        Assert.Equal(greeting, Text(startup, Greeting));
    }

    [Fact]
    public void Ca03_ASystemWithARegion_FallsBackToTheLanguageOfAMod()
    {
        var mod = Mod("portuguese", "pt", Metadata("Português") + Entry(Greeting, "Olá"));

        var startup = Load("pt_BR", BaseGame(), mod);

        Assert.Equal("pt", startup.Catalogue.Language);
        Assert.Equal("Olá", Text(startup, Greeting));
    }

    [Fact]
    public void Ca03_TwoModsWithTheSameLanguage_TheLastOneWins()
    {
        var first = Mod("first", "es", Entry(Greeting, "Buenas"), languageFile: false);
        var second = Mod("second", "es", Entry(Greeting, "Saludos"), languageFile: false);

        var startup = Load("es", BaseGame(), first, second);

        Assert.Equal("Saludos", Text(startup, Greeting));
        Assert.Empty(startup.Report.Mods);
    }

    [Fact]
    public void Ca03_TheLanguagesOfModsComeAfterThoseOfTheGame()
    {
        var mod = Mod("aragonese", "an", Metadata("Aragonés"));

        var startup = Load("es", BaseGame(), mod);

        Assert.Equal(["en", "es", "an"], startup.Chooser.Options.Select(option => option.Code.Value));
    }

    // The engine gets one translation per installed language, asked by the code the catalogue knows it by.
    [Fact]
    public void TheInstalledLanguages_AreListedByTheCodeTheCatalogueKnows()
    {
        var mod = Mod("brazilian", "pt_BR", Metadata("Português"));

        var startup = Load("es", BaseGame(), mod);

        Assert.Equal(["en", "es", "pt_BR"], startup.Languages);
        Assert.All(startup.Languages, language => Assert.NotEmpty(startup.Catalogue.StaticTexts(language)));
    }

    [Fact]
    public void Ca26_ASavedLanguageThatIsGone_UsesTheDefaultAndKeepsTheSetting()
    {
        _store.Saved = "fr";

        var startup = Load("es_ES", BaseGame());

        Assert.False(startup.BlocksStartup);
        Assert.Equal("es", startup.Catalogue.Language);
        Assert.Equal("fr", _store.Saved);
        Assert.Equal(0, _store.Writes);
    }

    [Fact]
    public void ASavedLanguageThatIsInstalled_WinsOverTheSystem()
    {
        _store.Saved = "en";

        var startup = Load("es_ES", BaseGame());

        Assert.Equal("en", startup.Catalogue.Language);
    }

    [Fact]
    public void Ca25_AMalformedFileOfTheGame_BlocksTheStartWithFileLineAndKeyInEnglish()
    {
        var game = BaseGame();
        Write(game, "es", "bad.po", Header("es") + Entry("ui.test.twice", "Hola") + Entry("ui.test.twice", "Otra"));

        var startup = Load("es", game);

        Assert.True(startup.BlocksStartup);
        var error = Assert.Single(startup.Errors);
        Assert.Contains("bad.po:", error, StringComparison.Ordinal);
        Assert.Contains("[ui.test.twice]", error, StringComparison.Ordinal);
        Assert.Empty(startup.Catalogue.Diagnostics);
    }

    [Fact]
    public void Ca25_AWrongPatternOfTheGame_BlocksTheStart()
    {
        var game = BaseGame();
        Write(game, "es", "wrong.po", Header("es") + Entry("ui.test.broken", "{open"));

        var startup = Load("es", game);

        Assert.True(startup.BlocksStartup);
        Assert.Contains("wrong.po:", Assert.Single(startup.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void Ca25_AMalformedFileOfAMod_MarksTheModAndTheGameStarts()
    {
        var mod = Mod("broken", "es", Entry(Greeting, "Uno") + Entry(Greeting, "Dos"), languageFile: false);

        var startup = Load("es", BaseGame(), mod);

        Assert.False(startup.BlocksStartup);
        Assert.Equal("Hola", Text(startup, Greeting));
        var section = Assert.Single(startup.Report.Mods);
        Assert.Equal("mod:broken", section.Origin);
        Assert.Equal(Greeting, Assert.Single(section.Errors).Key);
    }

    [Fact]
    public void ATextOfAModWithoutGlyph_IsAWarningOnTheModAndIsStillShown()
    {
        var mod = Mod("cyrillic", "es", Entry(Greeting, "Привет"), languageFile: false);

        var startup = TextBootstrap.Load([BaseGame(), mod], _store, "es", codePoint => codePoint < 0x400);

        Assert.False(startup.BlocksStartup);
        Assert.Equal("Привет", Text(startup, Greeting));
        var section = Assert.Single(startup.Report.Mods);
        Assert.Empty(section.Errors);
        Assert.Equal(6, section.Warnings.Count);
        Assert.All(section.Warnings, warning => Assert.Equal("MissingGlyph", warning.Kind));
        Assert.StartsWith(
            "character without glyph in the game's typeface: U+041F",
            section.Warnings[0].Detail,
            StringComparison.Ordinal);
        Assert.Equal(Greeting, section.Warnings[0].Key);
    }

    // The texts of the game are checked by CA-22, not reported at run time: the base game has no mod row.
    [Fact]
    public void ATextOfTheGameWithoutGlyph_AddsNoReport()
    {
        var startup = TextBootstrap.Load([BaseGame()], _store, "es", _ => false);

        Assert.Empty(startup.Report.Mods);
        Assert.False(startup.BlocksStartup);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGameWithoutEnglish_BlocksTheStartInsteadOfThrowing(bool folderExists)
    {
        var folder = Path.Combine(_root, "empty", "locale");
        if (folderExists)
        {
            Write(new LocaleLayer("base", folder), "es", "language.po", Header("es") + Metadata("Español"));
        }

        var startup = Load("es", new LocaleLayer("base", folder));

        Assert.True(startup.BlocksStartup);
        Assert.Contains("'en'", Assert.Single(startup.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void TheRealTextsOfTheGame_StartInEnglishAndSpanish()
    {
        var folder = Path.Combine(LocaleData.RepositoryRoot(), "data");

        var startup = Load("es", TextBootstrap.Layers(folder, _root, []).ToArray());

        Assert.Empty(startup.Errors);
        Assert.Equal(["en", "es"], startup.Chooser.Options.Select(option => option.Code.Value));
    }

    [Fact]
    public void Layers_AreTheGameAndThenTheActiveModsInOrder()
    {
        var layers = TextBootstrap.Layers("game-data", "mods-folder", ["beta", "alpha"]);

        Assert.Equal(["base", "mod:beta", "mod:alpha"], layers.Select(layer => layer.Origin));
        Assert.Equal(Path.Combine("game-data", "locale"), layers[0].Folder);
        Assert.Equal(Path.Combine("mods-folder", "beta", "data", "locale"), layers[1].Folder);
    }

    [Fact]
    public void ToTextEntries_CopiesEveryField()
    {
        var set = new LocaleSet(
            new Dictionary<string, IReadOnlyList<PoEntry>> { ["es"] = [new PoEntry(Greeting, "Hola", "base", "a.po", 7)] },
            []);

        var entries = PoEntryMapper.ToTextEntries(set);

        Assert.Equal([new TextEntry(Greeting, "Hola", "base", "a.po", 7)], entries["es"]);
    }

    private TextStartup Load(string system, params LocaleLayer[] layers) => TextBootstrap.Load(layers, _store, system);

    private static string Text(TextStartup startup, string key)
    {
        Assert.True(TextKey.TryCreate(key, out var textKey));
        return startup.Catalogue.Text(textKey);
    }

    private LocaleLayer BaseGame()
    {
        var layer = new LocaleLayer("base", Path.Combine(_root, "base", "locale"));
        foreach (var (code, name, greeting) in new[] { ("en", "English", "Hello"), ("es", "Español", "Hola") })
        {
            Write(layer, code, "language.po", Header(code) + Metadata(name));
            Write(layer, code, "texts.po", Header(code) + Entry(Greeting, greeting));
        }

        return layer;
    }

    private LocaleLayer Mod(string id, string code, string body, bool languageFile = true)
    {
        var layer = new LocaleLayer("mod:" + id, Path.Combine(_root, id, "locale"));
        Write(layer, code, languageFile ? "language.po" : "texts.po", Header(code) + body);
        return layer;
    }

    private static void Write(LocaleLayer layer, string code, string file, string content)
    {
        var folder = Directory.CreateDirectory(Path.Combine(layer.Folder, code)).FullName;
        File.WriteAllText(Path.Combine(folder, file), content);
    }

    private static string Header(string code) =>
        $"msgid \"\"\nmsgstr \"\"\n\"Language: {code}\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n";

    private static string Entry(string key, string text) => $"msgid \"{key}\"\nmsgstr \"{text}\"\n\n";

    private static string Metadata(string name) =>
        Entry("language.name", name)
        + Entry("language.genders", "none")
        + Entry("language.plural_categories", "one other")
        + Entry("language.decimal_separator", ".")
        + Entry("language.group_separator", ",");

    private sealed class Store : ILanguageSettingStore
    {
        public string? Saved { get; set; }

        public int Writes { get; private set; }

        public string? Read() => Saved;

        public void Write(string language)
        {
            Saved = language;
            Writes++;
        }

        public void Clear()
        {
            Saved = null;
            Writes++;
        }
    }
}
