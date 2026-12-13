using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>The rates of data/ that price a roads plan (roads F5), already in exact units. The work of the surface
/// depends on the road type and is given with each surface.</summary>
/// <param name="PlantRemovalWork">`plant_removal_h`, owned by terraforming.</param>
/// <param name="DeckWorkPerM">`deck_build_hours_per_m`.</param>
/// <param name="PierWorkPerM2">`pier_build_hours_per_m2`.</param>
/// <param name="DeckWoodPerM">`deck_wood_m3_per_m`.</param>
/// <param name="PierWoodPerM2">`pier_wood_m3_per_m2`.</param>
public sealed record RoadWorkRates(
    Duration PlantRemovalWork,
    Duration DeckWorkPerM,
    Duration PierWorkPerM2,
    Volume DeckWoodPerM,
    Volume PierWoodPerM2);

/// <summary>Reference hours of work and wood of a part of a roads plan (roads F5). Each part is rounded half up
/// once, so a total is the exact sum of its parts. The earthworks of terraforming are not counted here.
/// </summary>
public readonly record struct RoadWorkCost(Duration Work, Volume Wood)
{
    private const long MillimetresPerMetre = 1_000;
    private const long SquareMillimetresPerSquareMetre = MillimetresPerMetre * MillimetresPerMetre;

    public static RoadWorkCost operator +(RoadWorkCost left, RoadWorkCost right) =>
        new(new(checked(left.Work.Milliseconds + right.Work.Milliseconds)), left.Wood + right.Wood);

    /// <summary>The surface of a road, footbridges excluded.</summary>
    public static RoadWorkCost Surface(long areaMm2, Duration workPerM2) =>
        new(new(Scaled(areaMm2, workPerM2.Milliseconds, SquareMillimetresPerSquareMetre)), default);

    /// <param name="lengthMm">The length of the footbridge seen from above.</param>
    /// <param name="pierAreaMm2">The height from the natural ground to the deck, summed along its length.</param>
    public static RoadWorkCost Footbridge(long lengthMm, long pierAreaMm2, RoadWorkRates rates)
    {
        ArgumentNullException.ThrowIfNull(rates);
        var work = checked(
            Scaled(lengthMm, rates.DeckWorkPerM.Milliseconds, MillimetresPerMetre)
            + Scaled(pierAreaMm2, rates.PierWorkPerM2.Milliseconds, SquareMillimetresPerSquareMetre));
        var wood = checked(
            Scaled(lengthMm, rates.DeckWoodPerM.CubicCentimetres, MillimetresPerMetre)
            + Scaled(pierAreaMm2, rates.PierWoodPerM2.CubicCentimetres, SquareMillimetresPerSquareMetre));

        return new(new(work), new(wood));
    }

    public static RoadWorkCost PlantRemoval(int plants, RoadWorkRates rates)
    {
        ArgumentNullException.ThrowIfNull(rates);
        ArgumentOutOfRangeException.ThrowIfNegative(plants);

        return new(new(checked(plants * rates.PlantRemovalWork.Milliseconds)), default);
    }

    /// <summary>The plants on the cells of a road that its earthworks do not already take (CA-22).</summary>
    /// <param name="plantCells">One cell per plant.</param>
    public static int PlantsToRemove(
        IEnumerable<GridCell> plantCells, ReadOnlySpan<CellRowRun> road, ReadOnlySpan<CellRowRun> earthworks)
    {
        ArgumentNullException.ThrowIfNull(plantCells);
        var count = 0;
        foreach (var cell in plantCells)
        {
            if (Contains(road, cell) && !Contains(earthworks, cell))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Contains(ReadOnlySpan<CellRowRun> runs, GridCell cell)
    {
        foreach (var run in runs)
        {
            if (run.Row == cell.Z && run.FirstX <= cell.X && cell.X <= run.LastX)
            {
                return true;
            }
        }

        return false;
    }

    // Int128 because an area in square millimetres times a rate does not fit in a long.
    private static long Scaled(long quantity, long ratePerUnit, long quantityPerUnit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(ratePerUnit);

        return checked((long)((((Int128)quantity * ratePerUnit) + (quantityPerUnit / 2)) / quantityPerUnit));
    }
}
