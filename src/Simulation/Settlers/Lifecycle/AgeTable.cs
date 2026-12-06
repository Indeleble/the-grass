using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Reads a table by age with linear interpolation, constant outside its ends (ciclo-de-vida, F2).</summary>
public static class AgeTable
{
    /// <remarks>The points are in increasing order of age, which the data loader validates.</remarks>
    public static Ratio ValueAt(IReadOnlyList<AgePoint> points, Ratio ageYears)
    {
        if (ageYears <= points[0].AgeYears)
        {
            return points[0].Value;
        }

        for (var i = 1; i < points.Count; i++)
        {
            if (ageYears < points[i].AgeYears)
            {
                return Interpolated(points[i - 1], points[i], ageYears);
            }
        }

        return points[^1].Value;
    }

    private static Ratio Interpolated(AgePoint from, AgePoint to, Ratio ageYears)
    {
        var progress = RatioMath.Divide(
            RatioMath.Subtract(ageYears, from.AgeYears), RatioMath.Subtract(to.AgeYears, from.AgeYears));
        var rise = RatioMath.Multiply(RatioMath.Subtract(to.Value, from.Value), progress);
        return RatioMath.Add(from.Value, rise);
    }
}
