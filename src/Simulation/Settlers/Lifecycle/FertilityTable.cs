using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Fertility at an age: linear interpolation of a table, zero outside it (ciclo-de-vida, F6).</summary>
public static class FertilityTable
{
    private static readonly Ratio Zero = new(0, 1);

    // Unlike the risk of death, the table does not stay constant past its ends: a mod's ends need not be zero.
    public static Ratio At(IReadOnlyList<AgePoint> points, Ratio ageYears) =>
        ageYears < points[0].AgeYears || ageYears > points[^1].AgeYears
            ? Zero
            : AgeTable.ValueAt(points, ageYears);
}
