using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A layer of ground that a batter climbs through: its vertical thickness at the edge and its angle.</summary>
/// <param name="ThicknessUnits">In units of elevation.</param>
/// <param name="MaxAngleDeg">The steepest bank its substrate holds; 90 is rock.</param>
public readonly record struct BatterStratum(int ThicknessUnits, double MaxAngleDeg);

/// <summary>The bank without a wall on a uniform slope (terraforming, rule 8 and F4).</summary>
public static class Batter
{
    /// <param name="terrainSlope">
    /// Rise over run of the ground, away from the edge, positive when it goes the way the batter does.
    /// </param>
    /// <returns>The width in metres, or null when the batter never meets the ground within the maximum.</returns>
    public static double? WidthM(ReadOnlySpan<BatterStratum> strata, Ratio terrainSlope, double maxWidthM) =>
        throw new NotImplementedException();
}
