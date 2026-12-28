using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Time;

/// <summary>Derives the world date from the step counter (ADR-0002 D1).</summary>
public sealed class Calendar
{
    // Universal constants and the fixed shape of the calendar (partida/tiempo, rules 1 and 2).
    private const int SecondsPerDay = 86_400;
    private const int SeasonsPerYear = 4;

    // The mean natural year of 365.25 days, a universal constant (partida/tiempo, F2).
    private const int NaturalDaysPerFourYears = 1_461;
    private const int YearsInThatSpan = 4;

    /// <summary>The world step must divide it, and therefore also a whole day (ADR-0002 D1).</summary>
    public const int SecondsPerHalfHour = 1_800;

    private readonly int _worldStepSeconds;
    private readonly int _daysPerSeason;
    private readonly int _startSecondOfDay;

    public Calendar(int worldStepSeconds, int daysPerSeason, int startSecondOfDay)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(worldStepSeconds);
        if (!IsWorldStep(worldStepSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(worldStepSeconds), worldStepSeconds, $"The world step must divide {SecondsPerHalfHour} seconds.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(daysPerSeason);
        ArgumentOutOfRangeException.ThrowIfNegative(startSecondOfDay);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startSecondOfDay, SecondsPerDay);
        if (!FallsOnAStep(startSecondOfDay, worldStepSeconds))
        {
            // Otherwise a step would cross midnight (partida/tiempo, rule 12).
            throw new ArgumentOutOfRangeException(
                nameof(startSecondOfDay), startSecondOfDay, "The start time must be a multiple of the world step.");
        }

        _worldStepSeconds = worldStepSeconds;
        _daysPerSeason = daysPerSeason;
        _startSecondOfDay = startSecondOfDay;

        // Computed once because reducing a Ratio costs a gcd and these never change.
        Factor = new Ratio(NaturalDaysPerFourYears, (long)YearsInThatSpan * SeasonsPerYear * daysPerSeason);
        NaturalDaysPerStep = new Ratio(
            Factor.Numerator * worldStepSeconds,
            Factor.Denominator * SecondsPerDay);
    }

    /// <returns>True if a step of this many seconds can be the world step.</returns>
    public static bool IsWorldStep(int seconds) => seconds > 0 && SecondsPerHalfHour % seconds == 0;

    /// <returns>True if a step starts at this second of the day.</returns>
    public static bool FallsOnAStep(int secondOfDay, int worldStepSeconds) => secondOfDay % worldStepSeconds == 0;

    /// <summary>Natural days that one day of the game is worth (partida/tiempo, F2).</summary>
    public Ratio Factor { get; }

    internal Ratio NaturalDaysPerStep { get; }

    internal long StepsPerDay => SecondsPerDay / _worldStepSeconds;

    /// <summary>The date after <paramref name="stepCount"/> steps since the start of the game.</summary>
    public WorldDate DateAt(long stepCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stepCount);
        var (days, secondOfDay) = MidnightsAt(stepCount);

        long daysPerYear = (long)_daysPerSeason * SeasonsPerYear;
        (long years, long dayOfYear) = Math.DivRem(days, daysPerYear);

        return new WorldDate(
            years,
            (Season)(dayOfYear / _daysPerSeason),
            (int)(dayOfYear % _daysPerSeason),
            secondOfDay);
    }

    /// <summary>The day of the game, counted from 1 and never starting again, in which a step runs.</summary>
    /// <param name="step">From 1; the one that closes a day still belongs to it.</param>
    public long DayOf(long step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        return MidnightsAt(step - 1).Passed + 1;
    }

    // 128 bits because the seconds of a large counter do not fit in a long (ADR-0002 D1).
    private (long Passed, int SecondOfDay) MidnightsAt(long stepCount)
    {
        Int128 seconds = ((Int128)stepCount * _worldStepSeconds) + _startSecondOfDay;
        (Int128 passed, Int128 secondOfDay) = Int128.DivRem(seconds, SecondsPerDay);
        return ((long)passed, (int)secondOfDay);
    }
}
