using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class WorldDateFormatterTests
{
    private static readonly SeasonId Spring = new("spring");

    [Theory]
    [InlineData("es", "Día 12, Primavera · 14:30")]
    [InlineData("en", "Day 12, Spring · 14:30")]
    public void Ca18_ADateWithTimeUsesThePatternOfTheLanguage(string language, string expected)
    {
        var formatter = Formatter(language);

        Assert.Equal(expected, formatter.DateWithTime(Date(hour: 14, minute: 30)));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("ar-SA")]
    [InlineData("fi-FI")]
    public void Ca18_TheTimeIsTwentyFourHoursWhateverTheMachineCulture(string machine)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(machine);
        try
        {
            Assert.Equal("Day 12, Spring · 14:30", Formatter("en").DateWithTime(Date(hour: 14, minute: 30)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("es", "Día 12, Primavera")]
    [InlineData("en", "Day 12, Spring")]
    public void Ca18_AShortDateHasNoTime(string language, string expected)
    {
        Assert.Equal(expected, Formatter(language).ShortDate(Date(hour: 14, minute: 30)));
    }

    [Theory]
    [InlineData(0, 0, "00:00")]
    [InlineData(5, 7, "05:07")]
    [InlineData(12, 0, "12:00")]
    [InlineData(23, 59, "23:59")]
    public void Ca18_TheTimeKeepsItsLeadingZeros(int hour, int minute, string expected)
    {
        var formatter = Formatter("en");

        Assert.Equal(expected, formatter.Time(hour, minute));
        Assert.Equal($"Day 12, Spring · {expected}", formatter.DateWithTime(Date(hour, minute)));
    }

    [Theory]
    [InlineData("es", "Año 3")]
    [InlineData("en", "Year 3")]
    public void Ca34_TheYearIsOnlyInTheCalendarText(string language, string expected)
    {
        var formatter = Formatter(language);

        Assert.Equal(expected, formatter.Year(Date()));
        Assert.DoesNotContain("3", formatter.ShortDate(Date()), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void Ca34_TheFirstAndLastDayOfASeasonAreShown(int day)
    {
        var date = new WorldDate(1, Spring, day, 0, 0);

        Assert.Equal($"Day {day}, Spring", Formatter("en").ShortDate(date));
    }

    [Fact]
    public void Ca34_TheTextsFollowTheLanguageOfTheCatalogue()
    {
        var catalogue = Catalogue("en");
        var formatter = new WorldDateFormatter(catalogue);

        catalogue.SelectLanguage("es");

        Assert.Equal("Día 12, Primavera", formatter.ShortDate(Date()));
    }

    [Theory]
    [InlineData(24, 0)]
    [InlineData(-1, 0)]
    [InlineData(0, 60)]
    [InlineData(0, -1)]
    public void OutOfRange_ATimeShowsTheMarkedKeyAndADiagnostic(int hour, int minute)
    {
        var formatter = Formatter("en");

        Assert.Equal("[[ui.calendar.time]]", formatter.Time(hour, minute));
        var diagnostic = Assert.Single(formatter.Diagnostics);
        Assert.Equal("ui.calendar.time", diagnostic.Key);
        Assert.Equal(TextDiagnosticKind.CompositionFailed, diagnostic.Kind);
    }

    [Fact]
    public void OutOfRange_TheSameTimeProblemIsReportedOnce()
    {
        var formatter = Formatter("en");

        formatter.Time(24, 0);
        formatter.Time(24, 0);

        Assert.Single(formatter.Diagnostics);
    }

    [Fact]
    public void UnknownSeason_ShowsTheMarkedNameKeyAndADiagnostic()
    {
        var catalogue = Catalogue("es");
        var date = new WorldDate(3, new SeasonId("monsoon"), 12, 14, 30);

        var text = new WorldDateFormatter(catalogue).ShortDate(date);

        Assert.Equal("Día 12, [[seasons.monsoon.name]]", text);
        var diagnostic = Assert.Single(catalogue.Diagnostics);
        Assert.Equal(TextDiagnosticKind.MissingKey, diagnostic.Kind);
        Assert.Equal("seasons.monsoon.name", diagnostic.Key);
    }

    [Fact]
    public void Types_TheValuesAreKept()
    {
        var date = new WorldDate(1, Spring, 1, 23, 59);

        Assert.Equal((1, Spring, 1, 23, 59), (date.Year, date.Season, date.Day, date.Hour, date.Minute));
        Assert.Equal("spring", date.Season.Value);
    }

    [Theory]
    [InlineData(0, 1, 0, 0)]
    [InlineData(1, 0, 0, 0)]
    [InlineData(1, 1, 24, 0)]
    [InlineData(1, 1, -1, 0)]
    [InlineData(1, 1, 0, 60)]
    [InlineData(1, 1, 0, -1)]
    public void Types_ADateOutOfRangeCannotBeBuilt(int year, int day, int hour, int minute)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorldDate(year, Spring, day, hour, minute));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Spring")]
    [InlineData("spring.name")]
    public void Types_ASeasonIdIsAContentId(string? value)
    {
        Assert.ThrowsAny<ArgumentException>(() => new SeasonId(value!));
    }

    [Fact]
    public void Types_ADateNeedsASeason()
    {
        Assert.Throws<ArgumentException>(() => new WorldDate(1, default, 1, 0, 0));
    }

    [Fact]
    public void Types_TheDefaultDateCannotBeFormatted()
    {
        var formatter = Formatter("en");

        Assert.Throws<InvalidOperationException>(() => formatter.ShortDate(default));
        Assert.Throws<InvalidOperationException>(() => formatter.DateWithTime(default));
        Assert.Throws<InvalidOperationException>(() => formatter.Year(default));
    }

    private static WorldDate Date(int hour = 0, int minute = 0) => new(3, Spring, 12, hour, minute);

    private static WorldDateFormatter Formatter(string language) => new(Catalogue(language));

    private static TextCatalogue Catalogue(string language)
    {
        var catalogue = new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>>
            {
                ["en"] = Entries(
                    ("ui.calendar.date", "Day {day}, {season}"),
                    ("ui.calendar.date_time", "Day {day}, {season} · {time}"),
                    ("ui.calendar.time", "{hour}:{minute}"),
                    ("ui.calendar.year", "Year {year}"),
                    ("seasons.spring.name", "Spring")),
                ["es"] = Entries(
                    ("ui.calendar.date", "Día {day}, {season}"),
                    ("ui.calendar.date_time", "Día {day}, {season} · {time}"),
                    ("ui.calendar.time", "{hour}:{minute}"),
                    ("ui.calendar.year", "Año {year}"),
                    ("seasons.spring.name", "Primavera")),
            },
            [Meta("en"), Meta("es")]);
        catalogue.SelectLanguage(language);
        return catalogue;
    }

    private static TextEntry[] Entries(params (string Key, string Text)[] entries) =>
        [.. entries.Select(entry => new TextEntry(entry.Key, entry.Text, "base", "x.po", 1))];

    private static LanguageMetadata Meta(string code) => new(code, code, null, '.', ',', ["none"], ["one", "other"]);
}
