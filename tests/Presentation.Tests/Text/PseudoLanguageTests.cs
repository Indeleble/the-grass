using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class PseudoLanguageTests
{
    private const int Margin = 40;

    private static readonly CultureInfo English = TextCulture.Create("en", '.', ',');

    [Theory]
    [InlineData(0, Margin, 0)]
    [InlineData(1, Margin, 2)]
    [InlineData(10, Margin, 14)]
    [InlineData(18, Margin, 26)]
    [InlineData(10, 0, 10)]
    [InlineData(10, 1, 11)]
    [InlineData(1, 200, 3)]
    [InlineData(10, 200, 30)]
    public void PseudoLength_IsTheIntegerCeilingOfTheGrowth(int length, int marginPct, int expected)
    {
        Assert.Equal(expected, PseudoLength.Of(length, marginPct));
    }

    [Theory]
    [InlineData("Colonos fallecidos", Margin, 26)]
    [InlineData("abcdefghij", Margin, 14)]
    [InlineData("abcdefghij", 200, 30)]
    [InlineData("Settlers é", Margin, 14)]
    public void Translate_PlainText_HasThePseudoLengthInTextElements(string text, int marginPct, int expected)
    {
        var pseudo = new PseudoLanguage(marginPct).Translate(text);

        Assert.Equal(expected, TextElements(pseudo));
    }

    // The brackets are never dropped, even when the margin leaves no room for them.
    [Theory]
    [InlineData("a", Margin, 3)]
    [InlineData("abcdefghij", 1, 12)]
    public void Translate_WhenTheMarginHasNoRoomForTheBrackets_AddsOnlyTheBrackets(string text, int marginPct, int expected)
    {
        var pseudo = new PseudoLanguage(marginPct).Translate(text);

        Assert.Equal(expected, TextElements(pseudo));
    }

    [Theory]
    [InlineData("Colonos fallecidos", 0)]
    [InlineData("{n, plural, one {a} other {b}}", 0)]
    [InlineData("", Margin)]
    public void Translate_WithNoMarginOrNoText_ChangesNothing(string text, int marginPct)
    {
        Assert.Equal(text, new PseudoLanguage(marginPct).Translate(text));
    }

    [Fact]
    public void Translate_MarksTheTextWithBracketsAndAccentedLatinLetters()
    {
        var pseudo = new PseudoLanguage(Margin).Translate("Settlers");

        Assert.StartsWith("[Šéttlérš", pseudo, StringComparison.Ordinal);
        Assert.EndsWith("]", pseudo, StringComparison.Ordinal);
    }

    [Fact]
    public void Translate_SameTextAndMargin_GivesTheSamePseudoText()
    {
        const string Pattern = "{n, plural, one {{n} settler left} other {{n} settlers left}}";

        Assert.Equal(new PseudoLanguage(Margin).Translate(Pattern), new PseudoLanguage(Margin).Translate(Pattern));
    }

    [Fact]
    public void Translate_GrowsOnlyTheLiteralTextAndKeepsNamesKeysAndBraces()
    {
        var pseudo = new PseudoLanguage(Margin).Translate("{count, plural, =0 {none} other {{count} left}}");

        Assert.Matches(@"^\[\{count, plural, =0 \{ñóñé[^{}]+\} other \{\{count\} léft[^{}]+\}\}\]$", pseudo);
    }

    [Theory]
    [InlineData("Plain text")]
    [InlineData("{resource}: depleted")]
    [InlineData("{count, number} units of {resource}")]
    [InlineData("{count, plural, =0 {No settlers} one {One settler} other {{count} settlers}}")]
    [InlineData("{who_sex, select, female {She sleeps} male {He sleeps} other {They sleep}}")]
    [InlineData("{count, plural, one {{who_sex, select, female {her bed} other {their bed}}} other {beds}}")]
    [InlineData("It''s {resource}''s turn")]
    [InlineData("'{'literal braces'}' and {resource}")]
    [InlineData("{count, plural, one {'{'one'}'} other {it''s {count}}}")]
    public void Translate_KeepsThePatternValidWithTheSameParameters(string pattern)
    {
        var pseudo = new PseudoLanguage(Margin).Translate(pattern);

        Assert.NotEqual(pattern, pseudo);
        Assert.Empty(new PatternValidator().Validate(new PatternSource("en.po", 1, "ui.test"), pseudo));
        Assert.Empty(ValidateAgainstEnglish(pattern, pseudo));
    }

    [Theory]
    [InlineData("{count, plural, one {{count} settler} other {{count} settlers}} near {resource}", 1)]
    [InlineData("{count, plural, one {{count} settler} other {{count} settlers}} near {resource}", 5)]
    public void Translate_ComposesWithTheSameArguments(string pattern, int count)
    {
        var arguments = TextArguments.Of(("count", count), ("resource", "water"));
        var composer = new MessageComposer();

        var composed = composer.TryCompose(new PseudoLanguage(Margin).Translate(pattern), arguments, English, out var text, out var error);

        Assert.True(composed, error);
        Assert.Contains($"{count} šéttlér", text, StringComparison.Ordinal);
        Assert.Contains("water", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Translate_KeepsApostrophesAndQuotedBracesReadableAfterComposing()
    {
        var pseudo = new PseudoLanguage(Margin).Translate("It''s '{'x'}'");

        var composed = new MessageComposer().TryCompose(pseudo, default, English, out var text, out var error);

        Assert.True(composed, error);
        Assert.StartsWith("[Ít'š {x}", text, StringComparison.Ordinal);
        Assert.Equal(PseudoLength.Of("It's {x}".Length, Margin), TextElements(text));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(201)]
    public void Constructor_MarginOutOfRange_Throws(int marginPct)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PseudoLanguage(marginPct));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(200)]
    public void Constructor_MarginOnTheBounds_IsAccepted(int marginPct)
    {
        Assert.NotNull(new PseudoLanguage(marginPct));
    }

    // Guard: the generator only turns a pattern into a pattern, so it cannot become an installed language.
    [Fact]
    public void Generator_ExposesNoLanguageCodeNorMetadata()
    {
        var members = typeof(PseudoLanguage)
            .GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(member => member.Name);

        Assert.Equal([".ctor", nameof(PseudoLanguage.Translate)], members.Order(StringComparer.Ordinal));
    }

    private static int TextElements(string text) => new StringInfo(text).LengthInTextElements;

    private static IReadOnlyList<TextDiagnostic> ValidateAgainstEnglish(string english, string pseudo)
    {
        var languages = new Dictionary<string, IReadOnlyList<TextEntry>>
        {
            ["en"] = [new TextEntry("ui.test", english, "base", "en.po", 1)],
            ["qa"] = [new TextEntry("ui.test", pseudo, "base", "qa.po", 1)],
        };
        LanguageMetadata[] metadata =
        [
            new("en", "English", null, '.', ',', ["none"], ["one", "other"]),
            new("qa", "Test", null, '.', ',', ["none"], ["one", "other"]),
        ];

        var signatures = new Dictionary<string, IReadOnlyDictionary<string, ParameterKind>>
        {
            ["ui.test"] = new Dictionary<string, ParameterKind> { ["who"] = ParameterKind.Settler },
        };

        return new EntryValidator("base", signatures)
            .Validate(languages, metadata)
            .Diagnostics;
    }
}
