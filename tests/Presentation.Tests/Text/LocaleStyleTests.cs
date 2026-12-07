using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>Spelling, forbidden subjects and the form rules of style (specification, rules 5 to 7).</summary>
public class LocaleStyleTests
{
    private static readonly string[] Languages = ["en", "es"];

    [Fact]
    public void Ca28_TheEnglishTextsHaveNoAmericanSpelling() =>
        AssertNone(LocaleStyle.AmericanSpellings(LocaleData.Base().All("en")));

    [Theory]
    [InlineData("Choose a color", 1)]
    [InlineData("The CENTER of town", 1)]
    [InlineData("3 meters of gray stone", 2)]
    [InlineData("Choose a colour", 0)]
    [InlineData("A centred, parametered centre", 0)]
    public void Ca28_OnlyWholeAmericanWordsMatch(string text, int matches) =>
        Assert.Equal(matches, LocaleStyle.AmericanSpellings([Entry("ui.a.title", text)]).Count);

    [Fact]
    public void Ca28_AQuotedLiteralInATranslatorNote_DoesNotCount()
    {
        var data = LocaleData.From("#. Godot calls it \"color\".\nmsgid \"ui.a.title\"\nmsgstr \"Colour\"", string.Empty);

        AssertNone(LocaleStyle.AmericanSpellings(data.All("en")));
    }

    [Fact]
    public void Ca16_NoKeyOrTextMentionsOrientation() =>
        AssertNone(LocaleStyle.OrientationMentions(Languages.SelectMany(LocaleData.Base().All)));

    [Theory]
    [InlineData("ui.settler.orientation", "x")]
    [InlineData("ui.settler.sexual_orientation.label", "x")]
    [InlineData("ui.settler.line", "Orientación: x")]
    [InlineData("ui.settler.line", "Gay")]
    public void Ca16_AKeyOrATextAboutOrientation_IsReported(string key, string text) =>
        Assert.Single(LocaleStyle.OrientationMentions([Entry(key, text)]));

    [Fact]
    public void Ca16_TheSexLine_IsAccepted() =>
        AssertNone(LocaleStyle.OrientationMentions([Entry("ui.settler.sex.label", "Sexo")]));

    [Fact]
    public void Style_TheBaseTextsKeepTheirForm() =>
        AssertNone(Languages.SelectMany(language => LocaleStyle.FormViolations(LocaleData.Base().All(language))).ToList());

    [Theory]
    [InlineData("ui.options.title.label", "Opciones Del Juego")]
    [InlineData("ui.options.title.label", "Opciones del Juego")]
    [InlineData("ui.options.reset.button", "Reset.")]
    [InlineData("ui.options.reset.button", "reset")]
    [InlineData("ui.options.reset.button", "{name} Settings")]
    [InlineData("ui.stock.count.label", "{count, plural, one {Item} other {Items.}}")]
    [InlineData("alerts.death.body", "{settler} has died")]
    [InlineData("alerts.death.body", "{count, plural, one {One has died.} other {{count} have died}}")]
    [InlineData("reasons.work.no_tool", "No tool")]
    public void Style_AWrongForm_IsReported(string key, string text) =>
        Assert.NotEmpty(LocaleStyle.FormViolations([Entry(key, text)]));

    [Theory]
    [InlineData("ui.options.title.label", "Opciones del juego")]
    [InlineData("ui.options.language.label", "Language: English")]
    [InlineData("ui.options.reset.button", "Reset…")]
    [InlineData("ui.stock.volume.label", "{count} m³ of SI units")]
    [InlineData("ui.stock.count.label", "{count, plural, one {{count} item} other {{count} items}}")]
    [InlineData("alerts.death.body", "{settler_sex, select, female {{settler} has died.} other {{settler} has died.}}")]
    [InlineData("alerts.death.title", "A death")]
    [InlineData("ui.options.help.tooltip", "Any form is left to text review.")]
    public void Style_ARightFormOrOneThatFormCannotDecide_IsAccepted(string key, string text) =>
        AssertNone(LocaleStyle.FormViolations([Entry(key, text)]));

    private static TextEntry Entry(string key, string text) => new(key, text, "base", "test.po", 1);

    private static void AssertNone(IReadOnlyList<string> problems) =>
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
}

internal static class LocaleStyle
{
    public static IReadOnlyList<string> AmericanSpellings(IEnumerable<TextEntry> english) =>
        throw new NotImplementedException();

    public static IReadOnlyList<string> OrientationMentions(IEnumerable<TextEntry> entries) =>
        throw new NotImplementedException();

    public static IReadOnlyList<string> FormViolations(IEnumerable<TextEntry> entries) =>
        throw new NotImplementedException();
}
