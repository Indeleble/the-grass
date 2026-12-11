using System;
using System.Collections.Generic;
using System.Globalization;

namespace TheGrass.Presentation.Text;

/// <summary>Writes the world's date and time with the patterns of the active language (ADR-0027 D4).</summary>
public sealed class WorldDateFormatter
{
    private const string SeasonTable = "seasons";

    private static readonly TextKey DateKey = new("ui.calendar.date");
    private static readonly TextKey DateTimeKey = new("ui.calendar.date_time");
    private static readonly TextKey TimeKey = new("ui.calendar.time");
    private static readonly TextKey YearKey = new("ui.calendar.year");

    private readonly ITextCatalogue _catalogue;
    private readonly List<TextDiagnostic> _diagnostics = [];
    private readonly HashSet<(int Hour, int Minute)> _reported = [];

    public WorldDateFormatter(ITextCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        _catalogue = catalogue;
    }

    /// <summary>Times that could not be shown. Missing texts, as an unknown season, are in the catalogue's diagnostics.</summary>
    public IReadOnlyList<TextDiagnostic> Diagnostics => _diagnostics;

    public string ShortDate(WorldDate date)
    {
        EnsureValid(date);
        return _catalogue.Format(DateKey, TextArguments.Of(("day", date.Day), ("season", SeasonName(date))));
    }

    public string DateWithTime(WorldDate date)
    {
        EnsureValid(date);
        var arguments = TextArguments.Of(
            ("day", date.Day),
            ("season", SeasonName(date)),
            ("time", Time(date.Hour, date.Minute)));
        return _catalogue.Format(DateTimeKey, arguments);
    }

    public string Year(WorldDate date)
    {
        EnsureValid(date);
        return _catalogue.Format(YearKey, TextArguments.Of(("year", date.Year)));
    }

    /// <summary>The 24-hour time; out of range it shows the marked key and records a diagnostic, it never throws.</summary>
    public string Time(int hour, int minute)
    {
        if (hour is < 0 or > WorldDate.LastHour || minute is < 0 or > WorldDate.LastMinute)
        {
            return OutOfRange(hour, minute);
        }

        // Given as text so that the leading zeros and the 24-hour clock never depend on a culture.
        return _catalogue.Format(TimeKey, TextArguments.Of(("hour", TwoDigits(hour)), ("minute", TwoDigits(minute))));
    }

    private static void EnsureValid(WorldDate date)
    {
        if (date == default)
        {
            throw new InvalidOperationException("The default WorldDate is not a date.");
        }
    }

    private static ContentArgument SeasonName(WorldDate date) => new(SeasonTable, date.Season.Value);

    private static string TwoDigits(int value) => value.ToString("00", CultureInfo.InvariantCulture);

    private string OutOfRange(int hour, int minute)
    {
        if (_reported.Add((hour, minute)))
        {
            var detail = string.Create(CultureInfo.InvariantCulture, $"time {hour}:{minute} is out of range");
            _diagnostics.Add(new TextDiagnostic(
                TextDiagnosticKind.CompositionFailed, string.Empty, string.Empty, 0, TimeKey.Value, detail, BlocksStartup: false));
        }

        return $"[[{TimeKey.Value}]]";
    }
}
