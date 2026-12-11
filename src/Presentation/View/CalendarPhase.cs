using System;
using TheGrass.Simulation.Time;

namespace TheGrass.Presentation.View;

/// <summary>The date and the hour as the view shows them, continuous between two steps; for drawing only.</summary>
/// <param name="Year">Counted from 1.</param>
/// <param name="Season">Season of the year.</param>
/// <param name="Day">Day of the season, counted from 1.</param>
/// <param name="SecondOfDay">World seconds since midnight, with their fraction.</param>
public readonly record struct CalendarPhase(long Year, Season Season, int Day, double SecondOfDay)
{
    /// <summary>From 0 at midnight to 1 at the next one.</summary>
    public double DayFraction => throw new NotImplementedException();

    /// <summary>From 0 at the start of the season to 1 at its end.</summary>
    public double SeasonPhase(int daysPerSeason) => throw new NotImplementedException();
}
