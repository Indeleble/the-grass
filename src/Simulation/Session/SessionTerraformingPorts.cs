using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

// What terraforming asks of the rest of the game and the root can already answer (story montaje-020a).

/// <summary>The free cell nearest to a point, by a plain walk of the grid.</summary>
// [PREGUNTA: aplicada la recomendada — the spatial index of ADR-0015 takes its place when it exists]
public sealed class GridNearestFreeCell(GridShape shape) : INearestFreeCell
{
    public bool TryFind(long xMm, long zMm, Func<CellIndex, bool> isFree, out CellIndex cell)
    {
        ArgumentNullException.ThrowIfNull(isFree);
        cell = default;
        var nearest = long.MaxValue;
        for (var index = 0; index < shape.CellCount; index++)
        {
            // Strictly nearer, so that a tie stays with the lower cell; and before asking, which is the dear part.
            var candidate = new CellIndex(index);
            var distance = SquaredDistanceMm(candidate, xMm, zMm);
            if (distance < nearest && isFree(candidate))
            {
                nearest = distance;
                cell = candidate;
            }
        }

        return nearest != long.MaxValue;
    }

    private long SquaredDistanceMm(CellIndex index, long xMm, long zMm)
    {
        var cell = shape.CellAt(index);
        var x = ((long)cell.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2) - xMm;
        var z = ((long)cell.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2) - zMm;
        return (x * x) + (z * z);
    }
}

/// <summary>The depth of the last sheet the water has published; dry until there is one.</summary>
// [PREGUNTA: aplicada la recomendada — the published sheet is the only per-cell water there is between saves, and
// it is asked for when a day closes: whoever mounts terraforming.underwater (020b) says how often it needs one]
public sealed class PublishedStockpileWater(WaterPublication water) : IStockpileWater
{
    // A unit of measure: a unit of water is an elevation unit (0.1 mm) over one square metre of the cell.
    private const int ElevationUnitsPerMillimetre = Elevation.UnitsPerMetre / 1000;
    private const int UnitsPerMillimetre =
        (int)WaterKernelCoefficients.UnitsPerElevationUnit * ElevationUnitsPerMillimetre;

    // Whole millimetres downwards: rounding up would call water what is not yet seen as water.
    public int DepthMm(CellIndex cell) =>
        water.Sheet is { } sheet ? sheet.Water.Span[cell.Value] / UnitsPerMillimetre : 0;
}

/// <summary>The roads terraforming asks about, whoever they turn out to be: they are mounted after it.</summary>
public sealed class DeferredRoadFootprints(IRoadFootprintReader target) : IRoadFootprintReader
{
    public IRoadFootprintReader Target { get; set; } = target;

    public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => throw new NotImplementedException();
}

/// <summary>No automatic stockpile on a road nor on a stockpile under water.</summary>
public sealed class AutomaticStockpileGround(IRoadFootprintReader roads, Stockpiles stockpiles)
    : IAutomaticStockpileGround
{
    public bool IsRoadOrWetPile(CellIndex cell) => roads.At(cell).Count > 0 || IsWetStockpile(cell);

    private bool IsWetStockpile(CellIndex cell) =>
        stockpiles.Ids.Any(id =>
            stockpiles.TryGet(id, out var stockpile) && stockpile.IsWet && stockpile.Cells.Contains(cell));
}
