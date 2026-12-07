using System;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>The identifier of a season, as the calendar publishes it.</summary>
public readonly record struct SeasonId
{
    public SeasonId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        if (!value.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '_'))
        {
            throw new ArgumentException($"'{value}' is not a season ID: use lowercase ASCII letters, digits and '_'.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }
}

/// <summary>A date and time of the world, as the view model receives it. <c>default</c> is not a date.</summary>
public readonly record struct WorldDate
{
    // Universal constants of the 24-hour clock.
    internal const int LastHour = 23;
    internal const int LastMinute = 59;

    public WorldDate(int year, SeasonId season, int day, int hour, int minute)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(hour);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hour, LastHour);
        ArgumentOutOfRangeException.ThrowIfNegative(minute);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minute, LastMinute);
        if (season.Value is null)
        {
            throw new ArgumentException("A date needs a season.", nameof(season));
        }

        Year = year;
        Season = season;
        Day = day;
        Hour = hour;
        Minute = minute;
    }

    public int Year { get; }

    public SeasonId Season { get; }

    public int Day { get; }

    public int Hour { get; }

    public int Minute { get; }
}
