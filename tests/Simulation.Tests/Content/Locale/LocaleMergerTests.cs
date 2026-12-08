using System;
using System.IO;
using System.Linq;
using TheGrass.Content.Locale;
using Xunit;

namespace TheGrass.Simulation.Tests.Content.Locale;

public sealed class LocaleMergerTests : IDisposable
{
    private const string Game = "game";
    private const string ModA = "mod:a";
    private const string ModB = "mod:b";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "locale-merger-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static string Header(string language) =>
        $"msgid \"\"\nmsgstr \"\"\n\"Language: {language}\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n";

    private static string Entry(string key, string text) => $"msgid \"{key}\"\nmsgstr \"{text}\"\n\n";

    private LocaleLayer Layer(string origin, string name, params (string Language, string File, string Content)[] files)
    {
        var folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        foreach (var (language, file, content) in files)
        {
            var directory = Path.Combine(folder, language);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, file), content);
        }

        return new LocaleLayer(origin, folder);
    }

    private static (string Language, string File, string Content) LanguageFile(string language) =>
        (language, "language.po", Header(language) + Entry("language.name", language));

    private static (string Language, string File, string Content) Ui(string language, params string[] keyAndTexts)
    {
        var body = string.Concat(Enumerable.Range(0, keyAndTexts.Length / 2).Select(i => Entry(keyAndTexts[2 * i], keyAndTexts[2 * i + 1])));
        return (language, "ui.po", Header(language) + body);
    }

    // Replaced entries stay below the winner, so the text in force is the last one of the key.
    private static string TextOf(LocaleSet set, string language, string key) =>
        set.Languages[language].Last(entry => entry.Key == key).Text;

    private static string[] StackOf(LocaleSet set, string language, string key) =>
        set.Languages[language].Where(entry => entry.Key == key).Select(entry => entry.Text).ToArray();

    // --- CA-08: merge by key ---

    [Fact]
    public void Merge_TwoModsDefineTheSameKey_TheLastInLoadOrderWins()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game"));
        var modA = Layer(ModA, "a", Ui("en", "ui.a", "from a", "ui.only_a", "only a"));
        var modB = Layer(ModB, "b", Ui("en", "ui.a", "from b"));

        var set = LocaleMerger.Merge([game, modA, modB]);

        Assert.Equal("from b", TextOf(set, "en", "ui.a"));
        Assert.Equal("only a", TextOf(set, "en", "ui.only_a"));
        Assert.False(set.HasErrors);
    }

    [Fact]
    public void Merge_ThreeLayersWithTheSameKey_KeepsTheEntryOfTheLastOne()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game"));
        var modA = Layer(ModA, "a", Ui("en", "ui.a", "from a"));
        var modB = Layer(ModB, "b", Ui("en", "ui.a", "from b"));

        var entry = LocaleMerger.Merge([game, modA, modB]).Languages["en"].Last(e => e.Key == "ui.a");

        Assert.Equal(ModB, entry.Origin);
    }

    // --- Replaced entries (CA-T023-3 and CA-T023-4) ---

    [Theory]
    [InlineData(false, "game|from a|from b")]
    [InlineData(true, "game|from b|from a")]
    public void Merge_ReplacedEntries_AreKeptBelowTheWinnerInLoadOrder(bool swapped, string expected)
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game"));
        var modA = Layer(ModA, "a", Ui("en", "ui.a", "from a"));
        var modB = Layer(ModB, "b", Ui("en", "ui.a", "from b"));

        var set = LocaleMerger.Merge(swapped ? [game, modB, modA] : [game, modA, modB]);

        Assert.Equal(expected, string.Join('|', StackOf(set, "en", "ui.a")));
    }

    // Presentation falls back to the entry of the game when it discards the language metadata of a mod (CA-T024-1).
    [Fact]
    public void Merge_AModRedefinesLanguageMetadata_TheEntryOfTheGameStaysBelowWithItsOrigin()
    {
        var game = Layer(Game, "game", LanguageFile("es"));
        var mod = Layer(ModA, "a", Ui("es", "language.name", "mod name"));

        var entries = LocaleMerger.Merge([game, mod]).Languages["es"].Where(entry => entry.Key == "language.name");

        Assert.Equal([(Game, "es"), (ModA, "mod name")], entries.Select(entry => (entry.Origin, entry.Text)));
    }

    [Fact]
    public void Merge_TheSameLayersTwice_GivesTheSameEntriesInTheSameOrder()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.b", "game b", "ui.a", "game a"));
        var modA = Layer(ModA, "a", Ui("en", "ui.b", "a b", "ui.a", "a a"));
        var modB = Layer(ModB, "b", Ui("en", "ui.a", "b a"));

        var first = LocaleMerger.Merge([game, modA, modB]).Languages["en"];
        var second = LocaleMerger.Merge([game, modA, modB]).Languages["en"];

        Assert.Equal(first, second);
        Assert.Equal(["en", "game a", "a a", "b a", "game b", "a b"], first.Select(entry => entry.Text));
    }

    [Fact]
    public void Merge_ModWithAFormError_LeavesNothingInTheStack()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game"));
        var broken = Layer(ModA, "a", Ui("en", "ui.a", "from a", "Bad Key", "x"));
        var good = Layer(ModB, "b", Ui("en", "ui.a", "from b"));

        var set = LocaleMerger.Merge([game, broken, good]);

        Assert.Equal(["game", "from b"], StackOf(set, "en", "ui.a"));
    }

    [Fact]
    public void Merge_OnlyTheBaseGame_HasOneEntryPerKey()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.b", "b", "ui.a", "a"));

        var keys = LocaleMerger.Merge([game]).Languages["en"].Select(entry => entry.Key);

        Assert.Equal(["language.name", "ui.a", "ui.b"], keys);
    }

    [Fact]
    public void Merge_ModTranslatesAnotherModsKey_OnlyThatLanguageChanges()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game en"));
        var modA = Layer(ModA, "a", LanguageFile("es"), Ui("es", "ui.a", "mod a es"));
        var modB = Layer(ModB, "b", Ui("es", "ui.a", "mod b es"));

        var set = LocaleMerger.Merge([game, modA, modB]);

        Assert.Equal("game en", TextOf(set, "en", "ui.a"));
        Assert.Equal("mod b es", TextOf(set, "es", "ui.a"));
    }

    // --- Untranslated entries ---

    [Fact]
    public void Merge_EmptyOrFuzzyEntryInALaterLayer_DoesNotReplaceTheTranslatedOne()
    {
        var fuzzy = Header("en") + "#, fuzzy\nmsgid \"ui.a\"\nmsgstr \"draft\"\n\n" + Entry("ui.b", "");
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game", "ui.b", "game b"));
        var mod = Layer(ModA, "a", ("en", "ui.po", fuzzy));

        var set = LocaleMerger.Merge([game, mod]);

        Assert.Equal("game", TextOf(set, "en", "ui.a"));
        Assert.Equal("game b", TextOf(set, "en", "ui.b"));
        Assert.False(set.HasErrors);
    }

    // --- Discovery ---

    [Fact]
    public void Merge_ModBringsANewLanguageWithLanguageFile_ItIsOffered()
    {
        var game = Layer(Game, "game", LanguageFile("en"));
        var mod = Layer(ModA, "a", LanguageFile("pt_BR"), Ui("pt_BR", "ui.a", "olá"));

        var set = LocaleMerger.Merge([game, mod]);

        Assert.Equal(["en", "pt_BR"], set.Languages.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.Equal("olá", TextOf(set, "pt_BR", "ui.a"));
    }

    [Fact]
    public void Merge_FolderWithoutLanguageFile_IsNotOfferedAndLeavesAWarningForItsOrigin()
    {
        var game = Layer(Game, "game", LanguageFile("en"));
        var mod = Layer(ModA, "a", Ui("fr", "ui.a", "salut"));

        var set = LocaleMerger.Merge([game, mod]);

        Assert.DoesNotContain("fr", set.Languages.Keys);
        var notice = Assert.Single(set.Notices);
        Assert.Equal(ModA, notice.Origin);
        Assert.Equal(LocaleNoticeKind.LanguageWithoutLanguageFile, notice.Kind);
        Assert.False(set.HasErrors);
    }

    [Fact]
    public void Merge_EmptyLanguageFolder_IsNotOfferedAndLeavesAWarning()
    {
        var game = Layer(Game, "game", LanguageFile("en"));
        Directory.CreateDirectory(Path.Combine(game.Folder, "de"));

        var set = LocaleMerger.Merge([game]);

        Assert.DoesNotContain("de", set.Languages.Keys);
        Assert.Equal(LocaleNoticeKind.LanguageWithoutLanguageFile, Assert.Single(set.Notices).Kind);
    }

    [Fact]
    public void Merge_LanguageWithoutAnyEntry_DoesNotExist()
    {
        var onlyHeader = ("es", "language.po", Header("es"));
        var game = Layer(Game, "game", LanguageFile("en"), onlyHeader);

        var set = LocaleMerger.Merge([game]);

        Assert.DoesNotContain("es", set.Languages.Keys);
    }

    [Fact]
    public void Merge_LayerWhoseFolderDoesNotExist_ContributesNothing()
    {
        var game = Layer(Game, "game", LanguageFile("en"));
        var modWithoutTexts = new LocaleLayer(ModA, Path.Combine(_root, "missing"));

        var set = LocaleMerger.Merge([game, modWithoutTexts]);

        Assert.Empty(set.Notices);
        Assert.Single(set.Languages);
    }

    // --- Origin ---

    [Fact]
    public void Merge_MergedKey_KeepsOriginFileAndLine()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game"));

        var entry = LocaleMerger.Merge([game]).Languages["en"].Single(e => e.Key == "ui.a");

        Assert.Equal(Game, entry.Origin);
        Assert.Equal(Path.Combine(game.Folder, "en", "ui.po"), entry.File);
        Assert.Equal(6, entry.Line);
    }

    // --- Inherited gender ---

    [Fact]
    public void Merge_ModChangesANameWithoutItsGender_KeepsTheEarlierGenderAndWarns()
    {
        var names = Ui("es", "resources.firewood.name", "Leña", "resources.firewood.name.gender", "feminine");
        var game = Layer(Game, "game", LanguageFile("es"), names);
        var mod = Layer(ModA, "a", Ui("es", "resources.firewood.name", "Madera"));

        var set = LocaleMerger.Merge([game, mod]);

        Assert.Equal("Madera", TextOf(set, "es", "resources.firewood.name"));
        Assert.Equal("feminine", TextOf(set, "es", "resources.firewood.name.gender"));
        var notice = Assert.Single(set.Notices);
        Assert.Equal(LocaleNoticeKind.InheritedGender, notice.Kind);
        Assert.Equal(ModA, notice.Origin);
        Assert.Equal("resources.firewood.name", notice.Detail.Key);
        Assert.False(set.HasErrors);
    }

    [Fact]
    public void Merge_ModChangesANameAndItsGender_DoesNotWarn()
    {
        var names = Ui("es", "resources.firewood.name", "Leña", "resources.firewood.name.gender", "feminine");
        var game = Layer(Game, "game", LanguageFile("es"), names);
        var mod = Layer(ModA, "a", Ui("es", "resources.firewood.name", "Tronco", "resources.firewood.name.gender", "masculine"));

        var set = LocaleMerger.Merge([game, mod]);

        Assert.Empty(set.Notices);
        Assert.Equal("masculine", TextOf(set, "es", "resources.firewood.name.gender"));
    }

    [Fact]
    public void Merge_ModChangesANameWhoseEarlierEntryHasNoGender_DoesNotWarn()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "resources.firewood.name", "Firewood"));
        var mod = Layer(ModA, "a", Ui("en", "resources.firewood.name", "Logs"));

        Assert.Empty(LocaleMerger.Merge([game, mod]).Notices);
    }

    // --- Order and form errors ---

    [Fact]
    public void Merge_Entries_AreSortedByKeyInOrdinalOrder()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.b", "b", "ui.a_b", "ab", "ui.a.b", "a dot b", "ui.a", "a"));

        var keys = LocaleMerger.Merge([game]).Languages["en"].Select(e => e.Key).ToArray();

        Assert.Equal(["language.name", "ui.a", "ui.a.b", "ui.a_b", "ui.b"], keys);
    }

    [Fact]
    public void Merge_ModWithAFormError_IsLeftOutAndFlaggedWithItsOrigin()
    {
        var game = Layer(Game, "game", LanguageFile("en"), Ui("en", "ui.a", "game"));
        var broken = Layer(ModA, "a", Ui("en", "ui.a", "from a", "Bad Key", "x"));
        var good = Layer(ModB, "b", Ui("en", "ui.b", "from b"));

        var set = LocaleMerger.Merge([game, broken, good]);

        Assert.True(set.HasErrors);
        var notice = Assert.Single(set.Notices);
        Assert.Equal(ModA, notice.Origin);
        Assert.Equal("Bad Key", notice.Detail.Key);
        Assert.Equal("game", TextOf(set, "en", "ui.a"));
        Assert.Equal("from b", TextOf(set, "en", "ui.b"));
    }

    [Fact]
    public void Merge_FormErrorsOfSeveralFiles_AreAllReported()
    {
        var game = Layer(
            Game,
            "game",
            LanguageFile("en"),
            ("en", "a.po", Header("en") + Entry("Bad One", "x")),
            ("en", "b.po", Header("en") + Entry("Bad Two", "x")));

        var set = LocaleMerger.Merge([game]);

        Assert.Equal(["Bad One", "Bad Two"], set.Notices.Select(n => n.Detail.Key));
    }

    [Fact]
    public void Merge_SameKeyInTwoFilesOfTheSameOrigin_IsAFormError()
    {
        var game = Layer(
            Game,
            "game",
            LanguageFile("en"),
            ("en", "a.po", Header("en") + Entry("ui.a", "one")),
            ("en", "b.po", Header("en") + Entry("ui.a", "two")));

        var set = LocaleMerger.Merge([game]);

        Assert.True(set.HasErrors);
    }
}
