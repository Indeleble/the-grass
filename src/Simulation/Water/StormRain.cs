using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Water;

/// <summary>The rain a storm puts into the water step.</summary>
public static class StormRain
{
    // The climate is regional and there is one of it per valley (clima, rule 1).
    internal const int ValleyRegion = 0;

    // One whole in Q16.
    private const long Whole = 1L << 16;

    public static IReadOnlyList<RegionalRain> At(IRainSource source, long worldStep)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.TryGetStormStep(worldStep, out var storm))
        {
            return [];
        }

        // Each side is floored on its own, so that the steps of a storm add up to its depth (ADR-0023 D7).
        var units = FallenBy(storm, storm.CumulativeAfterQ16) - FallenBy(storm, storm.CumulativeBeforeQ16);

        return units == 0 ? [] : [new RegionalRain(ValleyRegion, checked((int)units))];
    }

    private static long FallenBy(StormStep storm, int cumulativeQ16) =>
        checked(storm.TotalDepth * cumulativeQ16) / Whole;
}
