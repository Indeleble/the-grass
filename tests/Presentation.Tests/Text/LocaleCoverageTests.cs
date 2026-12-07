using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>Coverage and coherence of the base game texts (ADR-0027 «Tests» 1 and 2).</summary>
public class LocaleCoverageTests
{
    private const string Name = "msgid \"resources.firewood.name\"\nmsgstr ";

    [Fact]
    public void TheBaseLocale_IsReadWithoutFormErrorsAndOffersEnglishAndSpanish()
    {
        var data = LocaleData.Base();

        AssertNone(data.FormErrors);
        Assert.Contains(data.All("en"), entry => entry.Key == "language.name");
        Assert.Contains(data.All("es"), entry => entry.Key == "language.name");
    }

    [Fact]
    public void Ca24_SpanishHasEveryEnglishKeyAndEveryGender() => AssertNone(LocaleCoverage.Missing(LocaleData.Base()));

    [Fact]
    public void Coherence_TheBaseLanguagesHaveNoHolePluralOrGenderError() =>
        AssertNone(LocaleCoverage.Incoherences(LocaleData.Base()));

    [Fact]
    public void Coherence_TheBaseLanguagesDeclareTheCategoriesTheLibraryReturns() =>
        AssertNone(LocaleCoverage.CategoryMismatches(LocaleData.Base()));

    [Fact]
    public void OnlyLanguageFiles_PassEveryCheck()
    {
        var data = LocaleData.From(string.Empty, string.Empty);

        AssertNone(LocaleCoverage.Missing(data));
        AssertNone(LocaleCoverage.Incoherences(data));
        AssertNone(LocaleCoverage.CategoryMismatches(data));
    }

    [Theory]
    [InlineData("")]
    [InlineData("msgid \"ui.menu.play.button\"\nmsgstr \"\"")]
    [InlineData("#, fuzzy\nmsgid \"ui.menu.play.button\"\nmsgstr \"Jugar\"")]
    public void Ca24_AnAbsentEmptyOrFuzzySpanishText_IsListedWithItsFile(string spanish)
    {
        var data = LocaleData.From("msgid \"ui.menu.play.button\"\nmsgstr \"Play\"", spanish);

        var missing = Assert.Single(LocaleCoverage.Missing(data));

        Assert.Contains("'ui.menu.play.button'", missing, StringComparison.Ordinal);
        Assert.Contains(spanish.Length == 0 ? "en/test.po" : "es/test.po", missing, StringComparison.Ordinal);
    }

    [Fact]
    public void Ca24_AnEmptyEnglishText_IsListed()
    {
        var data = LocaleData.From("msgid \"ui.menu.play.button\"\nmsgstr \"\"", "msgid \"ui.menu.play.button\"\nmsgstr \"Jugar\"");

        var missing = Assert.Single(LocaleCoverage.Missing(data));

        Assert.Contains("en/test.po", missing, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\nmsgid \"resources.firewood.name.gender\"\nmsgstr \"\"")]
    public void Ca24_ASpanishNameWithoutGender_IsListed(string gender)
    {
        var data = LocaleData.From(Name + "\"Firewood\"", Name + "\"Leña\"" + gender);

        var missing = Assert.Single(LocaleCoverage.Missing(data));

        Assert.Contains("resources.firewood.name.gender", missing, StringComparison.Ordinal);
        Assert.Contains("es/test.po", missing, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{resource_gender, select, feminine {{resource} agotada} other {{resource} agotado}}")]
    [InlineData("{settler_sex, select, female {{settler} y {resource}} other {{settler} y {resource}}}")]
    public void Coherence_AGenderOrSexSelectOverAnEnglishParameter_IsAccepted(string spanish)
    {
        var data = LocaleData.From(
            "msgid \"alerts.empty.body\"\nmsgstr \"{settler} has no {resource}.\"",
            $"msgid \"alerts.empty.body\"\nmsgstr \"{spanish}\"");

        AssertNone(LocaleCoverage.Incoherences(data));
    }

    [Theory]
    [InlineData("{amount}", TextDiagnosticKind.UnknownParameter)]
    [InlineData("{amount_sex, select, other {x}}", TextDiagnosticKind.ReservedSuffix)]
    [InlineData("{count, plural, few {x} other {y}}", TextDiagnosticKind.UndeclaredPluralCategory)]
    public void Coherence_AHoleOrPluralThatEnglishDoesNotAllow_IsReported(string spanish, TextDiagnosticKind kind)
    {
        var data = LocaleData.From(
            "msgid \"ui.stock.title\"\nmsgstr \"{count}\"",
            $"msgid \"ui.stock.title\"\nmsgstr \"{spanish}\"");

        var incoherences = LocaleCoverage.Incoherences(data);

        Assert.Contains(incoherences, line => line.Contains(kind.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("one few other")]
    [InlineData("other")]
    public void Coherence_CategoriesThatDifferFromTheLibrary_AreReported(string spanishCategories)
    {
        var data = LocaleData.From(string.Empty, string.Empty, spanishCategories);

        var mismatch = Assert.Single(LocaleCoverage.CategoryMismatches(data));

        Assert.Contains("'es'", mismatch, StringComparison.Ordinal);
    }

    private static void AssertNone(IReadOnlyList<string> problems) =>
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
}

/// <summary>The PO entries of a set of languages, read with the game's own reader.</summary>
internal sealed class LocaleData
{
    public IReadOnlyList<string> FormErrors => throw new NotImplementedException();

    /// <summary>The texts of the base game: the real 'data/locale', never a copy.</summary>
    public static LocaleData Base() => throw new NotImplementedException();

    /// <summary>English and Spanish with their metadata plus the given entries, for boundary cases.</summary>
    public static LocaleData From(string english, string spanish, string spanishCategories = "one other") =>
        throw new NotImplementedException();

    /// <summary>Every entry of a language, translated or not.</summary>
    public IReadOnlyList<TextEntry> All(string language) => throw new NotImplementedException();
}

internal static class LocaleCoverage
{
    public static IReadOnlyList<string> Missing(LocaleData data) => throw new NotImplementedException();

    public static IReadOnlyList<string> Incoherences(LocaleData data) => throw new NotImplementedException();

    public static IReadOnlyList<string> CategoryMismatches(LocaleData data) => throw new NotImplementedException();
}
