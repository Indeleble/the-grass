using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class MessageComposerTests
{
    private const string Plural =
        "{count, plural, one {{count, number} colono} other {{count, number} colonos}}";

    private readonly MessageComposer _composer = new();

    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    [InlineData("ru-RU")]
    [InlineData("ja-JP")]
    [InlineData("sv-SE")]
    public void Ca17_TheNumberDoesNotDependOnTheMachineCulture(string machineCulture)
    {
        var catalogue = NumberCatalogue('.', ',');
        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            CultureInfo.CurrentUICulture = new CultureInfo(machineCulture);

            Assert.Equal("1,234.5", catalogue.Format(new TextKey("ui.number"), TextArguments.Of(("x", 1234.5m))));
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = previous;
        }
    }

    [Fact]
    public void Ca17_TheSeparatorsComeFromTheLanguageFile()
    {
        var catalogue = NumberCatalogue(',', '.');

        Assert.Equal("1.234,5", catalogue.Format(new TextKey("ui.number"), TextArguments.Of(("x", 1234.5m))));
    }

    [Theory]
    [InlineData(1, "1 colono")]
    [InlineData(3, "3 colonos")]
    [InlineData(0, "0 colonos")]
    [InlineData(21, "21 colonos")]
    public void Ca27_SpanishPlural(int count, string expected)
    {
        var catalogue = PluralCatalogue();
        catalogue.SelectLanguage("es");

        Assert.Equal(expected, catalogue.Format(new TextKey("ui.settlers"), TextArguments.Of(("count", count))));
    }

    [Theory]
    [InlineData(1, "1 settler")]
    [InlineData(3, "3 settlers")]
    public void Ca27_EnglishPlural(int count, string expected)
    {
        var catalogue = PluralCatalogue();

        Assert.Equal(expected, catalogue.Format(new TextKey("ui.settlers"), TextArguments.Of(("count", count))));
    }

    [Fact]
    public void Ca27_ADecimalCountChoosesThePluralByItsValue()
    {
        var catalogue = PluralCatalogue();

        Assert.Equal("1.5 settlers", catalogue.Format(new TextKey("ui.settlers"), TextArguments.Of(("count", 1.5m))));
    }

    [Fact]
    public void Ca15_AValueIsInsertedAsIsAndNeverInterpretedAsAPattern()
    {
        var catalogue = new TextCatalogue(
            Languages(("ui.arrived", "{name} arrived"), ("ui.arrived", "{name} llegó")),
            [Meta("en"), Meta("es")]);

        Assert.Equal("O'Neil {x} arrived", catalogue.Format(new TextKey("ui.arrived"), TextArguments.Of(("name", "O'Neil {x}"))));
        Assert.Equal("It''s {x} arrived", catalogue.Format(new TextKey("ui.arrived"), TextArguments.Of(("name", "It''s {x}"))));
        Assert.Equal("'{x}' arrived", catalogue.Format(new TextKey("ui.arrived"), TextArguments.Of(("name", "'{x}'"))));
    }

    [Fact]
    public void FormatWithoutParameters_ResolvesApostropheEscapes()
    {
        var catalogue = new TextCatalogue(Languages(("ui.quote", "It''s '{'here'}'"), ("ui.quote", "x")), [Meta("en"), Meta("es")]);

        Assert.Equal("It's {here}", catalogue.Format(new TextKey("ui.quote"), default));
        Assert.Equal("It's {here}", catalogue.StaticTexts("en")[new TextKey("ui.quote")]);
    }

    [Fact]
    public void FormatFallsBackThroughTheChainAndComposesWithTheCultureOfTheFoundLanguage()
    {
        var catalogue = new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>>
            {
                ["en"] = [Entry("ui.n", "{n, plural, one {one} other {other}}")],
                ["es"] = [],
            },
            [Meta("en"), Meta("es")]);
        catalogue.SelectLanguage("es");

        Assert.Equal("one", catalogue.Format(new TextKey("ui.n"), TextArguments.Of(("n", 1))));
        Assert.Contains(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.MissingTranslation);
    }

    [Fact]
    public void AMissingParameter_ShowsTheMarkedKeyAndRecordsADiagnosticWithoutThrowing()
    {
        var catalogue = PluralCatalogue();

        var text = catalogue.Format(new TextKey("ui.settlers"), default);

        Assert.Equal("[[ui.settlers]]", text);
        var diagnostic = Assert.Single(catalogue.Diagnostics);
        Assert.Equal(TextDiagnosticKind.CompositionFailed, diagnostic.Kind);
        Assert.False(diagnostic.BlocksStartup);
    }

    [Fact]
    public void TextWhereANumberIsExpected_ShowsTheMarkedKey()
    {
        var catalogue = PluralCatalogue();

        Assert.Equal("[[ui.settlers]]", catalogue.Format(new TextKey("ui.settlers"), TextArguments.Of(("count", "many"))));
        Assert.Single(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.CompositionFailed);
    }

    [Fact]
    public void FormatOfAKeyThatDoesNotExist_ShowsTheMarkedKeyWithAMissingKeyDiagnostic()
    {
        var catalogue = PluralCatalogue();

        Assert.Equal("[[ui.nothing]]", catalogue.Format(new TextKey("ui.nothing"), default));
        Assert.Single(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.MissingKey);
    }

    [Theory]
    [InlineData("{x, foo}")]
    [InlineData("{x, number, foo}")]
    [InlineData("{x")]
    [InlineData("{missing}")]
    [InlineData("{n, plural, one {a}}")]
    public void TryCompose_CatchesEveryExceptionTheLibraryRaises(string pattern)
    {
        var composed = _composer.TryCompose(pattern, TextArguments.Of(("x", 1), ("n", 5)), CultureInfo.InvariantCulture, out var text, out var error);

        Assert.False(composed);
        Assert.Equal(string.Empty, text);
        Assert.NotEmpty(error);
    }

    [Theory]
    [InlineData("en", "one other")]
    [InlineData("es", "one many other")]
    [InlineData("pt-BR", "one many other")]
    public void Categories_TheLibraryProducesWhatTheLanguageDeclares(string code, string declared)
    {
        var culture = TextCulture.Create(code, '.', ',');

        Assert.Empty(_composer.UnproducibleCategories(Meta(code, declared.Split(' ')), culture));
    }

    [Fact]
    public void Categories_SpanishMayOmitTheOptionalManyCategory()
    {
        var culture = TextCulture.Create("es", '.', ',');

        Assert.Empty(_composer.UnproducibleCategories(Meta("es", ["one", "other"]), culture));
    }

    [Fact]
    public void Categories_ALanguageTheLibraryDoesNotKnowIsDetected()
    {
        var unknown = _composer.UnproducibleCategories(Meta("xx", ["one", "other"]), CultureInfo.InvariantCulture);

        Assert.Equal(["one"], unknown);
    }

    [Fact]
    public void Arguments_AcceptTextAndWholeAndDecimalNumbers()
    {
        var arguments = TextArguments.Of(("text", "a"), ("whole", 1), ("long", 2L), ("decimal", 3.5m), ("a_1", "b"));

        Assert.Equal(5, arguments.Values.Count);
    }

    [Fact]
    public void Arguments_Default_IsEmpty()
    {
        Assert.Empty(default(TextArguments).Values);
        Assert.Empty(TextArguments.Of().Values);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Count")]
    [InlineData("a b")]
    [InlineData("a.b")]
    [InlineData("settler_sex")]
    [InlineData("resource_gender")]
    public void Arguments_WithAnInvalidOrReservedName_Throw(string name)
    {
        Assert.Throws<ArgumentException>(() => TextArguments.Of((name, 1)));
    }

    [Fact]
    public void Arguments_WithARepeatedName_Throw()
    {
        Assert.Throws<ArgumentException>(() => TextArguments.Of(("a", 1), ("a", 2)));
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(1.5f)]
    public void Arguments_RejectFloatingPointWithAHintToUseDecimal(object value)
    {
        var thrown = Assert.Throws<ArgumentException>(() => TextArguments.Of(("n", value)));

        Assert.Contains("decimal", thrown.Message);
    }

    [Fact]
    public void Arguments_RejectOtherTypesAndNull()
    {
        Assert.Throws<ArgumentException>(() => TextArguments.Of(("n", new object())));
        Assert.Throws<ArgumentException>(() => TextArguments.Of(("n", null!)));
    }

    private static TextCatalogue NumberCatalogue(char decimalSeparator, char groupSeparator)
    {
        var language = Meta("en") with { DecimalSeparator = decimalSeparator, GroupSeparator = groupSeparator };
        return new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>> { ["en"] = [Entry("ui.number", "{x, number}")] },
            [language]);
    }

    private static TextCatalogue PluralCatalogue() =>
        new(
            Languages(("ui.settlers", "{count, plural, one {{count, number} settler} other {{count, number} settlers}}"), ("ui.settlers", Plural)),
            [Meta("en"), Meta("es")]);

    private static Dictionary<string, IReadOnlyList<TextEntry>> Languages((string Key, string Text) english, (string Key, string Text) spanish) =>
        new()
        {
            ["en"] = [Entry(english.Key, english.Text)],
            ["es"] = [Entry(spanish.Key, spanish.Text)],
        };

    private static TextEntry Entry(string key, string text) => new(key, text, "base", "x.po", 1);

    private static LanguageMetadata Meta(string code, string[]? categories = null) =>
        new(code, code, null, '.', ',', ["none"], categories ?? ["one", "other"]);
}
