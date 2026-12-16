using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The finished decks over the ground, cell by cell.</summary>
public interface IDeckSurface
{
    /// <summary>The height of the lowest finished deck over the cell; null where there is none.</summary>
    int? LowestDeckTenthMm(int x, int z);
}

/// <summary>What the decks do to the ground under them (roads rule 9).</summary>
/// <param name="MinClearanceTenthMm">`min_clearance_height_m`: less than this between the ground of a cell and
/// the deck over it, and the cell is a wall for whoever walks the ground.</param>
public sealed record UnderDeckRule(IDeckSurface Decks, int MinClearanceTenthMm);

/// <summary>A site on the deck of a footbridge: the second surface of its cell (ADR-0014 D4).</summary>
/// <param name="IsEnd">Whether it is one of the two ends of its deck, the only sites that meet the ground.</param>
public readonly record struct DeckSite(int X, int Z, int HeightTenthMm, bool IsEnd);

/// <summary>
/// Whether a step between neighbouring cells can be taken (roads rule 8; ADR-0014 D2). It is the same in both
/// directions and allocates nothing. Both ends of the step have to be inside the map.
/// </summary>
/// <param name="surface">The ground walked on: under a deck, the road or the terrain below it.</param>
/// <param name="maxWalkableRise">`max_walkable_slope_deg` as a rise over a run.</param>
/// <param name="underDeck">Null where there are no decks.</param>
public sealed class StepPassability(IRouteSurface surface, Ratio maxWalkableRise, UnderDeckRule? underDeck = null)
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

    /// <summary>Whether the step between the ground of a cell and a site of a deck can be taken, in either
    /// direction.</summary>
    public bool CanStepBetweenGroundAndDeck(int x, int z, DeckSite site)
    {
        if (!site.IsEnd || underDeck is null || underDeck.Decks.LowestDeckTenthMm(x, z) is not null
            || DirectionTowards(site.X - x, site.Z - z) is not { } direction || !CanStandOn(x, z))
        {
            return false;
        }

        var rise = (long)site.HeightTenthMm - surface.WalkedHeightTenthMm(x, z);

        return surface.IsSameBuiltRoad(x, z, site.X, site.Z)
            || (StepGeometry.IsOpen(surface, x, z, direction)
                && IsWithinSlope(rise, RunTenthMm(direction), maxWalkableRise));
    }

    private static StepDirection? DirectionTowards(int dx, int dz)
    {
        foreach (var direction in StepGeometry.Directions)
        {
            if (StepGeometry.Offset(direction) == (dx, dz))
            {
                return direction;
            }
        }

        return null;
    }

    /// <summary>Whether a deck leaves too little over the ground of the cell for anyone to walk under it.</summary>
    internal bool IsWallUnderDeck(int x, int z) =>
        underDeck?.Decks.LowestDeckTenthMm(x, z) is { } deck
        && (long)deck - surface.WalkedHeightTenthMm(x, z) < underDeck.MinClearanceTenthMm;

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
        (surface.Occupancy(x, z) & CellOccupancy.NoWalking) == 0 && !surface.IsWaterImpassable(x, z)
        && !IsWallUnderDeck(x, z);
}
