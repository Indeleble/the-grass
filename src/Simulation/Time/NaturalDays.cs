using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Time;

/// <summary>Natural days derived from the step counter (partida/tiempo, F2).</summary>
public static class NaturalDays
{
    /// <summary>Natural days elapsed after <paramref name="stepCount"/> steps since the start of the game.</summary>
    public static Ratio At(Calendar calendar, long stepCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stepCount);

        Ratio factor = calendar.Factor;
        var perStep = new Ratio(
            factor.Numerator * calendar.WorldStepSeconds,
            factor.Denominator * Calendar.SecondsPerDay);

        // Reducing the counter against the denominator first means that only a result too large for
        // a Ratio overflows, never an intermediate product (ADR-0004 D2).
        var counter = new Ratio(stepCount, perStep.Denominator);
        return new Ratio(checked(counter.Numerator * perStep.Numerator), counter.Denominator);
    }
}
