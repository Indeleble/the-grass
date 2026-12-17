using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Water;

/// <summary>The time one soil substep integrates, since the previous one (ADR-0013 D2).</summary>
/// <param name="ElapsedSteps">World steps since the previous substep.</param>
/// <param name="NaturalDaysQ16">Those steps in natural days, rounded so that the substeps add up without drift.</param>
public readonly record struct SoilSubstep(int ElapsedSteps, int NaturalDaysQ16);

/// <summary>
/// Which world steps run a soil moisture substep. It is a pure function of the step counter and the parameters,
/// never of the clock, the speed or the arrival of a readback (ADR-0013 D2).
/// </summary>
public sealed class SoilSubstepPlanner
{
    private const int Q16One = 1 << 16;

    private readonly int _stepsPerDay;
    private readonly int _startStepOfDay;
    private readonly int _leadSteps;
    private readonly Ratio _factor;

    public SoilSubstepPlanner(WorldTimeParameters time, HydrologyMoistureParameters moisture)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(moisture);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(moisture.SubstepsPerNaturalDay);
        ArgumentOutOfRangeException.ThrowIfNegative(moisture.LeadSteps);

        var calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);
        _stepsPerDay = checked((int)calendar.StepsPerDay);
        _startStepOfDay = time.StartSecondOfDay / time.WorldStepSeconds;
        _leadSteps = moisture.LeadSteps;
        _factor = calendar.Factor;
        SubstepsPerDay = CountPerDay(moisture.SubstepsPerNaturalDay, _factor);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(SubstepsPerDay, _stepsPerDay - _leadSteps, nameof(moisture));

        // The first day must still have its step p - R_h, or its time would fall into the second one.
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(_leadSteps, _stepsPerDay - _startStepOfDay, nameof(moisture));
    }

    public int SubstepsPerDay { get; }

    /// <param name="step">The world step being run, counted from 1.</param>
    /// <returns>The substep that runs with this step, or null if it runs none.</returns>
    public SoilSubstep? Plan(long step)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);

        // Moisture time runs the lead ahead of the world, so that the last substep of a day reaches its midnight.
        var until = checked(step + _startStepOfDay + _leadSteps);
        var reached = SubstepsUntil(until);
        if (reached == SubstepsUntil(until - 1))
        {
            return null;
        }

        var firstStepUntil = 1L + _startStepOfDay + _leadSteps;
        var isFirst = reached == SubstepsUntil(firstStepUntil - 1) + 1;
        var since = isFirst ? _startStepOfDay : TimeOfSubstep(reached - 1);
        return new SoilSubstep(checked((int)(until - since)), checked((int)(Q16At(until) - Q16At(since))));
    }

    private static int CountPerDay(int substepsPerNaturalDay, Ratio factor)
    {
        var scaled = checked(substepsPerNaturalDay * factor.Numerator);
        return checked((int)((scaled + factor.Denominator - 1) / factor.Denominator));
    }

    private long SubstepsUntil(long time) => (long)((Int128)time * SubstepsPerDay / _stepsPerDay);

    private long TimeOfSubstep(long ordinal) =>
        (long)((((Int128)ordinal * _stepsPerDay) + SubstepsPerDay - 1) / SubstepsPerDay);

    // Rounding the running total, and not each substep, is what keeps the sum exact.
    private long Q16At(long time) =>
        (long)((Int128)time * _factor.Numerator * Q16One / ((Int128)_factor.Denominator * _stepsPerDay));
}
