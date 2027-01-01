using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Where a stockpile may be and which ones can take what another leaves (rule 5).</summary>
public sealed class StockpilePlacement(
    ITerrainReader terrain, IStockpileObstacles obstacles, WorkOrders orders, Stockpiles stockpiles)
{
    /// <summary><see cref="ReasonCode.None"/> if a stockpile fits there. Never says anything of the water.</summary>
    public ReasonCode WhyNot(ImmutableArray<CellIndex> cells)
    {
        if (cells.Any(cell => cell.Value >= terrain.Shape.CellCount))
        {
            return StockpileRejections.NotOnMap;
        }

        // The smallest of all the cells, so that the order of the command does not change the reason.
        var obstacle = cells.Select(obstacles.At).Where(found => found != StockpileObstacle.None)
            .DefaultIfEmpty(StockpileObstacle.None)
            .Min();
        if (obstacle != StockpileObstacle.None)
        {
            return ReasonOf(obstacle);
        }

        if (IsUnderAWorkOrder(cells))
        {
            return StockpileRejections.WorkOrderFootprint;
        }

        // A canal locks both cells of its face, as it does for digging and filling.
        if (cells.Any(terrain.IsColumnLocked))
        {
            return StockpileRejections.DitchInFootprint;
        }

        return IsOverAStockpile(cells) ? StockpileRejections.StockpileInFootprint : ReasonCode.None;
    }

    public bool IsUnderAWorkOrder(ImmutableArray<CellIndex> cells) =>
        cells.Any(cell => orders.TryGetUnfinishedAt(cell, out _));

    /// <summary>The stockpiles that can receive what leaves this one: the nearest first, ties by id.</summary>
    public IReadOnlyList<StockpileId> ReceiversFor(StockpileId source)
    {
        stockpiles.TryGet(source, out var from);
        return [.. ReceiversNear(CentreOf(from.Cells)).Where(id => id != source)];
    }

    /// <summary>The stockpiles that can receive what is left at a point: the nearest first, ties by id.</summary>
    internal IReadOnlyList<StockpileId> ReceiversNear((long X, long Z) origin)
    {
        return NearestFirst(
            origin, other => other.IsPrepared && !other.IsWet && !IsUnderAWorkOrder(other.Cells));
    }

    /// <summary>The stockpiles whose content may be reserved from a point, in the same order. One under a work order
    /// still is a source: what it keeps is carried away with its reservations.</summary>
    internal IReadOnlyList<StockpileId> SourcesNear((long X, long Z) origin) =>
        NearestFirst(origin, other => !other.IsWet);

    private IReadOnlyList<StockpileId> NearestFirst((long X, long Z) origin, Func<Stockpile, bool> serves) =>
    [
        .. stockpiles.Ids
            .Select(id => stockpiles.TryGet(id, out var other) ? other : default)
            .Where(serves)
            .OrderBy(other => SquaredDistance(origin, CentreOf(other.Cells)))
            .ThenBy(other => other.Id)
            .Select(other => other.Id),
    ];

    private bool IsOverAStockpile(ImmutableArray<CellIndex> cells) =>
        stockpiles.Ids.Any(id => stockpiles.TryGet(id, out var other) && other.Cells.Intersect(cells).Any());

    internal (long X, long Z) CentreOf(ImmutableArray<CellIndex> cells)
    {
        long x = 0;
        long z = 0;
        foreach (var index in cells)
        {
            var cell = terrain.Shape.CellAt(index);
            x += (cell.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2);
            z += (cell.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2);
        }

        return (x / cells.Length, z / cells.Length);
    }

    private static long SquaredDistance((long X, long Z) a, (long X, long Z) b) =>
        ((a.X - b.X) * (a.X - b.X)) + ((a.Z - b.Z) * (a.Z - b.Z));

    private static ReasonCode ReasonOf(StockpileObstacle obstacle) => obstacle switch
    {
        StockpileObstacle.Building => StockpileRejections.BuildingInFootprint,
        StockpileObstacle.Storage => StockpileRejections.StorageInFootprint,
        StockpileObstacle.Footbridge => StockpileRejections.FootbridgeOverhead,
        _ => throw new ArgumentOutOfRangeException(nameof(obstacle), obstacle, "Not an obstacle."),
    };
}
