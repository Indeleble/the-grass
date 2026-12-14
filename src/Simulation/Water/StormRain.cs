using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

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

    // With soil under it, the rain that falls on each cell is what its soil did not take on the first step of
    // the storm, shared out by the same fractions.
    internal static void Pour(StormStep storm, SoilWater soil, WaterState sheet)
    {
        for (var index = 0; index < soil.PendingRain.Length; index++)
        {
            var excess = soil.StormExcess[index];
            var owed = excess - (int)((long)excess * storm.CumulativeAfterQ16 / Whole);
            var poured = soil.PendingRain[index] - owed;
            if (poured <= 0)
            {
                continue;
            }

            var cell = new CellIndex(index);
            sheet.SetWater(cell, checked(sheet.WaterAt(cell) + poured));
            soil.PendingRain[index] = owed;
        }
    }

    private static long FallenBy(StormStep storm, int cumulativeQ16) =>
        checked(storm.TotalDepth * cumulativeQ16) / Whole;
}
