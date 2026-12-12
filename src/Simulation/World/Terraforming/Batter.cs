using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A layer of ground that a batter climbs through: its vertical thickness at the edge and its angle.</summary>
/// <param name="ThicknessUnits">In units of elevation.</param>
/// <param name="MaxAngleDeg">The steepest bank its substrate holds; 90 is rock.</param>
public readonly record struct BatterStratum(int ThicknessUnits, double MaxAngleDeg);

/// <summary>The bank without a wall on a uniform slope (terraforming, rule 8 and F4).</summary>
public static class Batter
{
    private const double VerticalDeg = 90;
    private const double HalfTurnDeg = 180;

    /// <param name="terrainSlope">
    /// Rise over run of the ground, away from the edge, positive when it goes the way the batter does.
    /// </param>
    /// <returns>The width in metres, or null when the batter never meets the ground within the maximum.</returns>
    public static double? WidthM(ReadOnlySpan<BatterStratum> strata, Ratio terrainSlope, double maxWidthM)
    {
        var slope = (double)terrainSlope.Numerator / terrainSlope.Denominator;
        var width = 0.0;
        foreach (var stratum in strata)
        {
            // A vertical face takes no width.
            if (stratum.ThicknessUnits == 0 || IsVertical(stratum.MaxAngleDeg))
            {
                continue;
            }

            var gain = Tangent(stratum.MaxAngleDeg) - slope;
            if (gain <= 0)
            {
                return null;
            }

            width += (double)stratum.ThicknessUnits / Elevation.UnitsPerMetre / gain;
        }

        return width <= maxWidthM ? width : null;
    }

    /// <summary>A face that stands upright, which has no tangent.</summary>
    internal static bool IsVertical(double angleDeg) => angleDeg >= VerticalDeg;

    internal static double Tangent(double degrees)
    {
        var radians = degrees * Math.PI / HalfTurnDeg;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }
}
