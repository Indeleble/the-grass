using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Whether a step between neighbouring cells can be taken (roads rule 8; ADR-0014 D2). It is the same in both
/// directions and allocates nothing. Both ends of the step have to be inside the map.
/// </summary>
/// <param name="surface">The ground walked on.</param>
/// <param name="maxWalkableRise">`max_walkable_slope_deg` as a rise over a run.</param>
public sealed class StepPassability(IRouteSurface surface, Ratio maxWalkableRise)
{
    private const int TenthsPerMm = 10;
    private const int PerMille = 1_000;

    /// <summary>A built road lifts the walls and the slope limit, never what stands on a cell or its water.
    /// </summary>
    public bool CanStep(int x, int z, StepDirection direction)
    {
        var (dx, dz) = StepGeometry.Offset(direction);
        if (!CanStandOn(x, z) || !CanStandOn(x + dx, z + dz))
        {
            return false;
        }

        return surface.IsSameBuiltRoad(x, z, x + dx, z + dz)
            || (StepGeometry.IsOpen(surface, x, z, direction)
                && IsWithinSlope(RiseTenthMm(x, z, direction), RunTenthMm(direction), maxWalkableRise));
    }

    /// <summary>The slope of the walked surface along the step, to the nearest per mille, halves away from zero;
    /// positive uphill.</summary>
    public int SlopePermille(int x, int z, StepDirection direction)
    {
        var run = RunTenthMm(direction);
        var scaled = RiseTenthMm(x, z, direction) * PerMille;

        return checked((int)((scaled + (Math.Sign(scaled) * (run / 2))) / run));
    }

    /// <summary>Whether a rise over a run, both in the same unit, is no steeper than the limit, up or down.
    /// </summary>
    public static bool IsWithinSlope(long rise, long run, Ratio maxRise) =>
        Int128.Abs(rise) * maxRise.Denominator <= (Int128)maxRise.Numerator * run;

    private static long RunTenthMm(StepDirection direction) => (long)StepGeometry.LengthMm(direction) * TenthsPerMm;

    private long RiseTenthMm(int x, int z, StepDirection direction)
    {
        var (dx, dz) = StepGeometry.Offset(direction);

        return (long)surface.WalkedHeightTenthMm(x + dx, z + dz) - surface.WalkedHeightTenthMm(x, z);
    }

    private bool CanStandOn(int x, int z) =>
        (surface.Occupancy(x, z) & CellOccupancy.NoWalking) == 0 && !surface.IsWaterImpassable(x, z);
}
