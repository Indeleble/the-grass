using System.IO;
using System.Linq;
using TheGrass.Game.Text;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class PseudoLanguageSwitchTests
{
    private const string WaterKey = "needs.water.name";

    private static readonly string Data = Path.Combine(LocaleData.RepositoryRoot(), "data");

    [Theory]
    [InlineData(true, "--pseudo-language")]
    [InlineData(true, "--verbose", "--pseudo-language")]
    [InlineData(false)]
    [InlineData(false, "--verbose")]
    [InlineData(false, "--pseudo-language=no")]
    public void TheOptionIsOnlyTheExactArgument(bool requested, params string[] arguments) =>
        Assert.Equal(requested, PseudoLanguageSwitch.IsRequested(arguments));

    [Fact]
    public void TheMarginIsTheOneOfData() => Assert.Equal(40, PseudoLanguageSwitch.ReadMargin(Data));

    [Fact]
    public void Ca20_EveryText_IsThePseudoLanguageOfItsEnglishPattern()
    {
        var startup = Start();

        var pseudo = PseudoLanguageSwitch.Create(startup, 40);

        var texts = pseudo.StaticTexts(pseudo.Language);
        var english = startup.Catalogue.StaticTexts("en");
        var expected = new PseudoLanguage(40);
        Assert.Equal(english.Keys, texts.Keys);
        Assert.Equal(expected.Translate("Water"), texts[Key(WaterKey)]);
        Assert.All(texts, text => Assert.True(text.Value.Length > english[text.Key].Length));
    }

    [Fact]
    public void ThePseudoLanguage_IsNotOfferedAndLeavesTheGameCatalogueAlone()
    {
        var startup = Start();

        PseudoLanguageSwitch.Create(startup, 40);

        Assert.Equal(["en", "es"], startup.Chooser.Options.Select(option => option.Code.Value));
        Assert.Equal("Water", startup.Catalogue.StaticTexts("en")[Key(WaterKey)]);
    }

    private static TextStartup Start() => TextBootstrap.Load(TextBootstrap.Layers(Data, Data, []), new NoSetting(), "en");

    private static TextKey Key(string value)
    {
        Assert.True(TextKey.TryCreate(value, out var key));
        return key;
    }

    private sealed class NoSetting : ILanguageSettingStore
    {
        public string? Read() => null;

        public void Write(string language)
        {
        }

        public void Clear()
        {
        }
    }
}
