using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The summary of the colony (ciclo-de-vida, «Requisitos de interfaz»): what is and what happened yesterday,
/// never what is to come.
/// </summary>
public readonly record struct LifecycleSummaryRow(
    int Childhood,
    int Adolescence,
    int Adulthood,
    int Maturity,
    int OldAge,
    int BirthsYesterday,
    int DeathsYesterday,
    int Deceased,
    double MeanAgeAtDeathYears);

/// <summary>Reads the summary from the sheets; it keeps no state of its own that is hashed or saved.</summary>
public sealed class LifecycleSummary
{
    // A universal constant, as in Calendar.
    private const int SecondsPerDay = 86_400;

    private readonly SettlerTable _settlers;
    private readonly LifeStageResolver _stages;
    private readonly Ratio _dayLength;

    // The part of the first day that was already gone when the game started.
    private readonly Ratio _goneBeforeStart;

    // The part that reads every sheet, kept until a sheet changes or the day does.
    private Past _past;
    private (long Revision, long Today) _pastOf = (-1, 0);

    public LifecycleSummary(SettlerTable settlers, Calendar calendar, LifeStageResolver stages)
    {
        ArgumentNullException.ThrowIfNull(settlers);
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(stages);
        _settlers = settlers;
        _stages = stages;
        _dayLength = calendar.Factor;
        _goneBeforeStart = RatioMath.Multiply(
            calendar.Factor, new Ratio(calendar.DateAt(0).SecondOfDay, SecondsPerDay));
    }

    /// <param name="counter">Natural days elapsed since the start of the game.</param>
    public LifecycleSummaryRow At(Ratio counter)
    {
        var today = DayOf(counter);
        if (_pastOf != (_settlers.Revision, today))
        {
            _past = ReadPast(today - 1);
            _pastOf = (_settlers.Revision, today);
        }

        Span<int> byStage = stackalloc int[Enum.GetValues<LifeStageId>().Length];
        foreach (var id in _settlers.LivingIds)
        {
            var age = SettlerAge.YearsAt(counter, _settlers.Get(id).BirthCounter);
            byStage[(int)_stages.StageAt(age)]++;
        }

        return new LifecycleSummaryRow(
            byStage[(int)LifeStageId.Childhood],
            byStage[(int)LifeStageId.Adolescence],
            byStage[(int)LifeStageId.Adulthood],
            byStage[(int)LifeStageId.Maturity],
            byStage[(int)LifeStageId.OldAge],
            _past.Births,
            _past.Deaths,
            _past.Deceased,
            _past.MeanAgeAtDeathYears);
    }

    // Day n runs up to and including its midnight.
    private long DayOf(Ratio counter)
    {
        var days = RatioMath.Divide(RatioMath.Add(counter, _goneBeforeStart), _dayLength);
        var (whole, remainder) = Math.DivRem(days.Numerator, days.Denominator);
        return remainder > 0 ? whole + 1 : whole;
    }

    private Past ReadPast(long yesterday)
    {
        var births = 0;
        var deaths = 0;
        var deceased = 0;
        var ages = 0.0;

        // Sheets are never removed, so the ids run from 1 to Count.
        for (var value = 1; value <= _settlers.Count; value++)
        {
            var settler = _settlers.Get(new SettlerId(value));

            // A founder has no parents and was not born in the colony.
            if (yesterday > 0 && settler.Mother != default && DayOf(settler.BirthCounter) == yesterday)
            {
                births++;
            }

            if (settler.State == LifecycleState.Deceased)
            {
                deceased++;
                ages += (double)settler.Death.AgeYears.Numerator / settler.Death.AgeYears.Denominator;
                deaths += yesterday > 0 && DayOf(settler.Death.Counter) == yesterday ? 1 : 0;
            }
        }

        return new Past(births, deaths, deceased, deceased == 0 ? 0 : ages / deceased);
    }

    private readonly record struct Past(int Births, int Deaths, int Deceased, double MeanAgeAtDeathYears);
}
