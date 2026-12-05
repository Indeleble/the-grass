using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Time;

/// <summary>Derives the world date from the step counter (ADR-0002 D1).</summary>
public sealed class Calendar
{
    // Universal constants and the fixed shape of the calendar (partida/tiempo, rules 1 and 2).
    internal const int SecondsPerDay = 86_400;
    private const int SeasonsPerYear = 4;

    // The mean natural year of 365.25 days, a universal constant (partida/tiempo, F2).
    private const int NaturalDaysPerFourYears = 1_461;
    private const int YearsInThatSpan = 4;

    // ADR-0002 D1: a step must split half an hour, and therefore also a whole day.
    private const int SecondsPerHalfHour = 1_800;

    private readonly int _daysPerSeason;
    private readonly int _startSecondOfDay;

    public Calendar(int worldStepSeconds, int daysPerSeason, int startSecondOfDay)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(worldStepSeconds);
        if (SecondsPerHalfHour % worldStepSeconds != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(worldStepSeconds), worldStepSeconds, "The world step must divide 1800 seconds.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(daysPerSeason);
        ArgumentOutOfRangeException.ThrowIfNegative(startSecondOfDay);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startSecondOfDay, SecondsPerDay);
        if (startSecondOfDay % worldStepSeconds != 0)
        {
            // Otherwise a step would cross midnight (partida/tiempo, F1).
            throw new ArgumentOutOfRangeException(
                nameof(startSecondOfDay), startSecondOfDay, "The start time must be a multiple of the world step.");
        }

        WorldStepSeconds = worldStepSeconds;
        _daysPerSeason = daysPerSeason;
        _startSecondOfDay = startSecondOfDay;
    }

    /// <summary>Natural days that one day of the game is worth (partida/tiempo, F2).</summary>
    public Ratio Factor =>
        new(NaturalDaysPerFourYears, (long)YearsInThatSpan * SeasonsPerYear * _daysPerSeason);

    internal int WorldStepSeconds { get; }

    /// <summary>The date after <paramref name="stepCount"/> steps since the start of the game.</summary>
    public WorldDate DateAt(long stepCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stepCount);

        // 128 bits because the seconds of a large counter do not fit in a long (ADR-0002 D1).
        Int128 seconds = ((Int128)stepCount * WorldStepSeconds) + _startSecondOfDay;
        (Int128 days, Int128 secondOfDay) = Int128.DivRem(seconds, SecondsPerDay);

        long daysPerYear = (long)_daysPerSeason * SeasonsPerYear;
        (long years, long dayOfYear) = Math.DivRem((long)days, daysPerYear);

        return new WorldDate(
            years,
            (Season)(dayOfYear / _daysPerSeason),
            (int)(dayOfYear % _daysPerSeason),
            (int)secondOfDay);
    }
}
