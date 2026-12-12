using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Water;

/// <summary>The days of the spring flood of each year (hydrology rule 3).</summary>
public sealed class FloodPeak
{
    // Rule 3: the first day of the game is partial, so the peak never starts on it.
    private const int FirstPossibleDay = 2;

    private readonly KeyedRandom _random;
    private readonly RollPurpose _purpose;
    private readonly int _days;
    private readonly int _possibleStarts;

    public FloodPeak(
        KeyedRandom random, HydrologyRollPurposes purposes, HydrologyFloodParameters flood, int daysPerSeason)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(purposes);
        ArgumentNullException.ThrowIfNull(flood);

        _random = random;
        _purpose = purposes.ForFloodPeakDay;
        _days = flood.PeakDays;
        InflowFactor = flood.PeakInflowFactor;

        // Positive because the data are validated: the peak leaves the first day of the season.
        _possibleStarts = daysPerSeason - flood.PeakDays;
    }

    /// <summary>Extra inflow of the peak, in times the natural spring inflow of the year.</summary>
    public Ratio InflowFactor { get; }

    public bool Includes(WorldDate date)
    {
        if (date.Season != Season.Spring)
        {
            return false;
        }

        var daysIntoPeak = date.Day - FirstDayOf(date.Year);
        return daysIntoPeak >= 0 && daysIntoPeak < _days;
    }

    private int FirstDayOf(long year)
    {
        var key = new RollKey(_purpose, (ulong)year);
        return FirstPossibleDay + (int)_random.Below(key, (ulong)_possibleStarts);
    }
}
