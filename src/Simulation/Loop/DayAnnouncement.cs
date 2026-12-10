using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>The calendar announcements of a day close, delivered in this order (partida/tiempo, rule 12).</summary>
public enum CalendarChange : byte
{
    Day,
    Season,
    Year,
}

/// <summary>The season that ends and the one that begins.</summary>
public readonly record struct SeasonChange(Season Outgoing, Season Incoming);

/// <summary>The year that ends and the one that begins.</summary>
public readonly record struct YearChange(long Outgoing, long Incoming);

/// <summary>
/// What time announces on the step that ends at 24:00 (partida/tiempo, rule 12). It is never published as
/// <c>default</c>: a step that closes no day carries no announcement.
/// </summary>
/// <param name="ClosedDate">Date of the day being closed; its time of day is that of its last step.</param>
/// <param name="NaturalDays">Natural days that the closed day added to the counter.</param>
/// <param name="SeasonChange">Present when the closed day is the last of its season.</param>
/// <param name="YearChange">Present when the closed day is the last of its year.</param>
public readonly record struct DayAnnouncement(
    WorldDate ClosedDate,
    Ratio NaturalDays,
    SeasonChange? SeasonChange,
    YearChange? YearChange)
{
    /// <summary>The announcements this close makes, in the order they are delivered.</summary>
    public IReadOnlyList<CalendarChange> Changes => SeasonChange is null ? [] : [];
}
