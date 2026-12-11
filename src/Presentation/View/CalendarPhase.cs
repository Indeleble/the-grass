namespace TheGrass.Presentation.View;

/// <summary>The date and the hour as the view shows them, continuous between two steps; for drawing only.</summary>
/// <param name="Year">Counted from 1.</param>
/// <param name="SeasonIndex">Season of the year, from 0 for spring to 3 for winter.</param>
/// <param name="Day">Day of the season, counted from 1.</param>
/// <param name="SecondOfDay">World seconds since midnight, with their fraction.</param>
public readonly record struct CalendarPhase(long Year, int SeasonIndex, int Day, double SecondOfDay)
{
    // Universal constant.
    internal const int SecondsPerDay = 86_400;

    /// <summary>From 0 at midnight to 1 at the next one.</summary>
    public double DayFraction => SecondOfDay / SecondsPerDay;

    /// <summary>From 0 at the start of the season to 1 at its end.</summary>
    public double SeasonPhase(int daysPerSeason) => (Day - 1 + DayFraction) / daysPerSeason;
}
