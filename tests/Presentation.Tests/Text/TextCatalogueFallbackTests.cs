using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class TextCatalogueFallbackTests
{
    private const string Base = "base";

    private static readonly TextKey Greeting = new("ui.menu.greeting");

    [Fact]
    public void Ca05_KeyAbsentInTheActiveLanguage_UsesEnglishAndRecordsAWarningOnce()
    {
        var catalogue = Catalogue(English(("ui.menu.greeting", "Hello")), Language("es"));
        catalogue.SelectLanguage("es");

        Assert.Equal("Hello", catalogue.Text(Greeting));
        Assert.Equal("Hello", catalogue.Text(Greeting));

        var diagnostic = Assert.Single(catalogue.Diagnostics);
        Assert.Equal(TextDiagnosticKind.MissingTranslation, diagnostic.Kind);
        Assert.Equal(TextSeverity.Warning, diagnostic.Severity);
        Assert.False(diagnostic.BlocksStartup);
        Assert.Equal("ui.menu.greeting", diagnostic.Key);
    }

    [Fact]
    public void Ca05_EmptyTextInTheActiveLanguage_CountsAsAbsent()
    {
        var catalogue = Catalogue(English(("ui.menu.greeting", "Hello")), Language("es", ("ui.menu.greeting", "")));
        catalogue.SelectLanguage("es");

        Assert.Equal("Hello", catalogue.Text(Greeting));
        Assert.Single(catalogue.Diagnostics);
    }

    [Fact]
    public void TranslatedKey_IsReturnedWithoutDiagnostic()
    {
        var catalogue = Catalogue(English(("ui.menu.greeting", "Hello")), Language("es", ("ui.menu.greeting", "Hola")));
        catalogue.SelectLanguage("es");

        Assert.Equal("Hola", catalogue.Text(Greeting));
        Assert.Empty(catalogue.Diagnostics);
    }

    [Fact]
    public void Ca06_KeyAbsentEverywhere_ReturnsTheMarkedKeyAndDoesNotThrow()
    {
        var catalogue = Catalogue(English(), Language("es"));
        catalogue.SelectLanguage("es");

        var text = catalogue.Text(Greeting);

        Assert.Equal("[[ui.menu.greeting]]", text);
        var diagnostic = Assert.Single(catalogue.Diagnostics);
        Assert.Equal(TextDiagnosticKind.MissingKey, diagnostic.Kind);
        Assert.False(diagnostic.BlocksStartup);
    }

    [Theory]
    [InlineData("pt_BR")]
    [InlineData("pt")]
    [InlineData("en")]
    public void FallbackChain_TriesTheLanguageThenItsFallbackThenEnglish(string definedIn)
    {
        string[] order = ["pt_BR", "pt", "en"];
        var languages = order.ToDictionary(
            code => code,
            code => (IReadOnlyList<TextEntry>)(Array.IndexOf(order, code) >= Array.IndexOf(order, definedIn)
                ? [Entry("ui.x", code + " text", code)]
                : []));
        var catalogue = new TextCatalogue(languages, [Meta("en"), Meta("pt", fallback: "en"), Meta("pt_BR", fallback: "pt")]);
        catalogue.SelectLanguage("pt_BR");

        Assert.Equal(definedIn + " text", catalogue.Text(new TextKey("ui.x")));
    }

    [Fact]
    public void FallbackChain_WithoutDeclaredFallback_GoesStraightToEnglish()
    {
        var catalogue = Catalogue(English(("ui.menu.greeting", "Hello")), Language("es"));
        catalogue.SelectLanguage("es");

        Assert.Equal("Hello", catalogue.Text(Greeting));
    }

    [Fact]
    public void LanguageChain_NeverRepeatsALanguageEvenWithACycleLeftBehind()
    {
        var metadata = new Dictionary<string, LanguageMetadata>
        {
            ["en"] = Meta("en"),
            ["a"] = Meta("a", fallback: "b"),
            ["b"] = Meta("b", fallback: "a"),
        };

        Assert.Equal(["a", "b", "en"], LanguageChain.Resolve("a", metadata));
        Assert.Equal(["en"], LanguageChain.Resolve("en", metadata));
    }

    [Fact]
    public void EnglishIsTheLanguageBeforeAnySelection_AndSelectingAnUnknownLanguageThrows()
    {
        var catalogue = Catalogue(English(), Language("es"));

        Assert.Equal("en", catalogue.Language);
        Assert.Throws<ArgumentException>(() => catalogue.SelectLanguage("zz"));
        catalogue.SelectLanguage("es");
        Assert.Equal("es", catalogue.Language);
    }

    [Fact]
    public void DiscardedEntry_IsIgnoredAndTheFallbackIsUsed()
    {
        var catalogue = Catalogue(
            English(("ui.menu.greeting", "Hello")),
            Language("es", ("ui.menu.greeting", "Hola {")),
            discarded: new HashSet<(string, string)> { ("es", "ui.menu.greeting") });
        catalogue.SelectLanguage("es");

        Assert.Equal("Hello", catalogue.Text(Greeting));
    }

    [Fact]
    public void LanguageMetadataEntries_AreNotTexts()
    {
        var catalogue = Catalogue(English(("language.name", "English")), Language("es"));

        Assert.Equal("[[language.name]]", catalogue.Text(new TextKey("language.name")));
    }

    [Fact]
    public void StaticTexts_ReturnsEveryTextWithoutParametersResolvedThroughTheFallback()
    {
        var catalogue = Catalogue(
            English(
                ("ui.a", "Alpha"),
                ("ui.b", "Beta"),
                ("ui.count", "{n} items"),
                ("ui.plural", "{n, plural, one {x} other {y}}"),
                ("resources.wood.name", "Wood"),
                ("resources.wood.name.gender", "none")),
            Language("es", ("ui.a", "Alfa"), ("ui.only_es", "Solo")));

        var texts = catalogue.StaticTexts("es");

        Assert.Equal("Alfa", texts[new TextKey("ui.a")]);
        Assert.Equal("Beta", texts[new TextKey("ui.b")]);
        Assert.Equal("Solo", texts[new TextKey("ui.only_es")]);
        Assert.Equal("Wood", texts[new TextKey("resources.wood.name")]);
        Assert.DoesNotContain(new TextKey("ui.count"), texts.Keys);
        Assert.DoesNotContain(new TextKey("ui.plural"), texts.Keys);
        Assert.DoesNotContain(new TextKey("resources.wood.name.gender"), texts.Keys);
        Assert.Contains(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.MissingTranslation && d.Key == "ui.b");
    }

    [Fact]
    public void StaticTexts_OfAnUnknownLanguage_Throws()
    {
        var catalogue = Catalogue(English(), Language("es"));

        Assert.Throws<ArgumentException>(() => catalogue.StaticTexts("zz"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ui..x")]
    [InlineData(".ui")]
    [InlineData("ui.")]
    [InlineData("Ui.x")]
    [InlineData("ui.ñ")]
    [InlineData("ui x")]
    public void TextKey_WithAnInvalidShape_Throws(string value)
    {
        Assert.Throws<ArgumentException>(() => new TextKey(value));
    }

    [Fact]
    public void TextKey_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new TextKey(null!));
    }

    [Fact]
    public void DefaultTextKey_IsEmpty_AndAskingForItNeitherThrowsNorReturnsEmptyText()
    {
        var catalogue = Catalogue(English(), Language("es"));

        Assert.Equal(string.Empty, default(TextKey).Value);
        Assert.Equal("[[]]", catalogue.Text(default));
        Assert.Single(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.MissingKey);
    }

    [Fact]
    public void Ca25_TechnicalDiagnosticsNeverTravelThroughTheCatalogue()
    {
        var textTypes = new[] { typeof(ITextCatalogue), typeof(TextKey) };
        var diagnosticTypes = typeof(TextDiagnostic).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(TextDiagnostic).Namespace
                && (type == typeof(TextDiagnostic) || type.Name.EndsWith("Validator", StringComparison.Ordinal)));

        foreach (var type in diagnosticTypes)
        {
            var members = type.GetConstructors().Cast<MethodBase>()
                .Concat(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
            var used = members.SelectMany(member => member.GetParameters().Select(parameter => parameter.ParameterType))
                .Concat(type.GetProperties().Select(property => property.PropertyType));
            Assert.DoesNotContain(used, textTypes.Contains);
        }
    }

    [Fact]
    public void MissingKeyDiagnostic_IsAFixedEnglishSentence()
    {
        var catalogue = Catalogue(English(), Language("es"));

        catalogue.Text(Greeting);

        Assert.Contains("no text", catalogue.Diagnostics.Single().Detail);
    }

    private static TextCatalogue Catalogue(
        IReadOnlyList<TextEntry> english,
        IReadOnlyList<TextEntry> spanish,
        IReadOnlySet<(string, string)>? discarded = null) =>
        new(
            new Dictionary<string, IReadOnlyList<TextEntry>> { ["en"] = english, ["es"] = spanish },
            [Meta("en"), Meta("es")],
            discarded);

    private static List<TextEntry> English(params (string Key, string Text)[] texts) => Entries("en", texts);

    private static List<TextEntry> Language(string code, params (string Key, string Text)[] texts) => Entries(code, texts);

    private static List<TextEntry> Entries(string code, (string Key, string Text)[] texts) =>
        [.. texts.Select(text => Entry(text.Key, text.Text, code))];

    private static TextEntry Entry(string key, string text, string language) => new(key, text, Base, language + ".po", 1);

    private static LanguageMetadata Meta(string code, string? fallback = null) =>
        new(code, code, fallback, '.', ',', ["none"], ["one", "other"]);
}
