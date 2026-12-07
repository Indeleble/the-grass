using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class LanguageChooserTests
{
    [Theory]
    [InlineData("es", "es")]
    [InlineData("ja", "en")]
    public void Ca03_FirstStart_UsesTheSystemLanguageIfInstalledAndEnglishOtherwise(string system, string expected)
    {
        var setup = new Setup(system, null, "en", "es");

        var chosen = setup.Chooser.ApplyStartupLanguage();

        Assert.Equal(expected, chosen.Value);
        Assert.Equal(expected, setup.Catalogue.Language);
        Assert.Equal(0, setup.Store.Writes);
    }

    [Theory]
    [InlineData("es-MX", "es")]
    [InlineData("es_MX", "es")]
    [InlineData("es-419", "es")]
    [InlineData("pt_BR", "pt_BR")]
    [InlineData("pt-br", "pt_BR")]
    [InlineData("pt_PT", "pt")]
    [InlineData("zh-Hans-CN", "en")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    [InlineData("C.UTF-8", "en")]
    public void Ca04_SystemLanguage_MatchesWithRegionThenWithoutThenEnglish(string? system, string expectedFolder)
    {
        var setup = new Setup(system, null, "en", "es", "pt", "pt_BR");

        setup.Chooser.ApplyStartupLanguage();

        Assert.Equal(expectedFolder, setup.Catalogue.Language);
    }

    [Fact]
    public void Ca04_RegionalSystemLanguageWithOnlyThePlainLanguageInstalled_UsesThePlainOne()
    {
        var setup = new Setup("pt_BR", null, "en", "pt");

        Assert.Equal("pt", setup.Chooser.ApplyStartupLanguage().Value);
    }

    [Fact]
    public void Ca04_ScriptAndRegion_FallsBackToTheScriptBeforeThePlainLanguage()
    {
        var setup = new Setup("zh_Hans_CN", null, "en", "zh", "zh_Hans");

        Assert.Equal("zh-Hans", setup.Chooser.ApplyStartupLanguage().Value);
    }

    [Theory]
    [InlineData("es")]
    [InlineData("ES")]
    public void SavedSetting_WinsOverTheSystemLanguage(string saved)
    {
        var setup = new Setup("en", saved, "en", "es");

        Assert.Equal("es", setup.Chooser.ApplyStartupLanguage().Value);
        Assert.Equal("es", setup.Catalogue.Language);
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("")]
    [InlineData("not a code")]
    public void Ca26_SavedLanguageThatIsNotInstalled_UsesTheDefaultAndKeepsTheSetting(string saved)
    {
        var setup = new Setup("es", saved, "en", "es");

        setup.Chooser.ApplyStartupLanguage();

        Assert.Equal("es", setup.Catalogue.Language);
        Assert.Equal(saved, setup.Store.Saved);
        Assert.Equal(0, setup.Store.Writes);
        Assert.Equal(0, setup.Store.Clears);
    }

    [Fact]
    public void Ca26_WhenTheModComesBack_SoDoesItsLanguage()
    {
        var withoutMod = new Setup("es", "fr", "en", "es");
        withoutMod.Chooser.ApplyStartupLanguage();

        var withMod = new Setup("es", withoutMod.Store.Saved, "en", "es", "fr");

        Assert.Equal("fr", withMod.Chooser.ApplyStartupLanguage().Value);
    }

    [Fact]
    public void Ca32_ResetToDefault_ReturnsToTheSystemLanguageAndClearsTheSetting()
    {
        var setup = new Setup("es_MX", "en", "en", "es");
        setup.Chooser.ApplyStartupLanguage();

        var chosen = setup.Chooser.ResetToDefault();

        Assert.Equal("es", chosen.Value);
        Assert.Equal("es", setup.Catalogue.Language);
        Assert.Null(setup.Store.Saved);
        Assert.Equal(["es"], setup.Notified);
    }

    [Fact]
    public void Ca32_ResetToDefault_ClearsTheSettingOfAnAbsentLanguageToo()
    {
        var setup = new Setup("ja", "fr", "en", "es");

        Assert.Equal("en", setup.Chooser.ResetToDefault().Value);
        Assert.Null(setup.Store.Saved);
    }

    [Fact]
    public void Ca32_ResetToDefaultWithoutSetting_DoesNothing()
    {
        var setup = new Setup("es", null, "en", "es");
        setup.Chooser.ApplyStartupLanguage();

        var chosen = setup.Chooser.ResetToDefault();

        Assert.Equal("es", chosen.Value);
        Assert.Equal(0, setup.Store.Clears);
        Assert.Empty(setup.Notified);
    }

    [Fact]
    public void Ca01_Options_ListBaseLanguagesFirstThenModsInLoadOrder()
    {
        var setup = new Setup(
            null,
            null,
            Installed("de", "Deutsch", 2),
            Installed("es", "Español", 0),
            Installed("fr", "Français", 1),
            Installed("en", "English", 0));

        Assert.Equal(
            [("en", "English"), ("es", "Español"), ("fr", "Français"), ("de", "Deutsch")],
            setup.Chooser.Options.Select(option => (option.Code.Value, option.Name)));
    }

    [Fact]
    public void Ca01_TwoLanguagesWithTheSameName_AddTheirCode()
    {
        var setup = new Setup(
            null,
            null,
            Installed("en", "English", 0),
            Installed("es", "Español", 0),
            Installed("es_mx", "Español", 1));

        Assert.Equal(
            ["English", "Español (es)", "Español (es-MX)"],
            setup.Chooser.Options.Select(option => option.Name));
    }

    [Theory]
    [InlineData("fr", null)]
    [InlineData("fr", " ")]
    [InlineData("bad code", "Broken")]
    public void Ca01_LanguageWithoutValidNameOrCode_IsNotListed(string folder, string? name)
    {
        var setup = new Setup(null, null, Installed("en", "English", 0), Installed(folder, name!, 1));

        Assert.Equal("en", Assert.Single(setup.Chooser.Options).Code.Value);
    }

    [Fact]
    public void Ca01_LanguageWithoutMetadata_IsNotListed()
    {
        var setup = new Setup(null, null, Installed("en", "English", 0), new LanguageInstallation(default, 1));

        Assert.Single(setup.Chooser.Options);
    }

    [Fact]
    public void Ca01_TheSameCodeWrittenTwoWays_IsListedOnce()
    {
        var setup = new Setup(
            "pt-BR",
            null,
            Installed("en", "English", 0),
            Installed("pt-BR", "Mod", 2),
            Installed("pt_BR", "Português", 1));

        Assert.Equal(["English", "Português"], setup.Chooser.Options.Select(option => option.Name));
        setup.Chooser.ApplyStartupLanguage();
        Assert.Equal("pt_BR", setup.Catalogue.Language);
    }

    [Fact]
    public void Choose_SelectsInTheCatalogueSavesAndNotifies()
    {
        var setup = new Setup("en", null, "en", "es", "pt_BR");

        setup.Chooser.Choose(new LanguageCode("pt-br"));

        Assert.Equal("pt_BR", setup.Catalogue.Language);
        Assert.Equal("pt-BR", setup.Store.Saved);
        Assert.Equal(["pt-BR"], setup.Notified);
    }

    [Fact]
    public void Choose_ACodeThatIsNotListed_ThrowsAndChangesNothing()
    {
        var setup = new Setup("en", null, "en", "es");

        Assert.Throws<ArgumentException>(() => setup.Chooser.Choose(new LanguageCode("fr")));

        Assert.Equal("en", setup.Catalogue.Language);
        Assert.Equal(0, setup.Store.Writes);
        Assert.Empty(setup.Notified);
    }

    [Fact]
    public void Choose_TheDefaultCode_Throws()
    {
        var setup = new Setup("en", null, "en", "es");

        Assert.Throws<InvalidOperationException>(() => setup.Chooser.Choose(default));
        Assert.Equal(0, setup.Store.Writes);
    }

    private static LanguageInstallation Installed(string folder, string name, int loadOrder) =>
        new(new LanguageMetadata(folder, name, null, '.', ',', ["none"], ["one", "other"]), loadOrder);

    private sealed class Setup
    {
        public Setup(string? system, string? saved, params string[] baseLanguages)
            : this(system, saved, [.. baseLanguages.Select(code => Installed(code, code, 0))])
        {
        }

        public Setup(string? system, string? saved, params LanguageInstallation[] installed)
        {
            var metadata = installed.Select(language => language.Metadata).Where(language => language.IsValid).ToList();
            Catalogue = new TextCatalogue(new Dictionary<string, IReadOnlyList<TextEntry>>(), metadata);
            Store = new InMemoryStore { Saved = saved };
            Chooser = new LanguageChooser(Catalogue, Store, installed, system);
            Chooser.LanguageChanged += code => Notified.Add(code.Value);
        }

        public TextCatalogue Catalogue { get; }

        public InMemoryStore Store { get; }

        public LanguageChooser Chooser { get; }

        public List<string> Notified { get; } = [];
    }

    private sealed class InMemoryStore : ILanguageSettingStore
    {
        public string? Saved { get; set; }

        public int Writes { get; private set; }

        public int Clears { get; private set; }

        public string? Read() => Saved;

        public void Write(string language)
        {
            Saved = language;
            Writes++;
        }

        public void Clear()
        {
            Saved = null;
            Clears++;
        }
    }
}
