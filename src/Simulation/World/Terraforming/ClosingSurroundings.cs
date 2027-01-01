using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a closing finds around it in the real world (terraforming, rule 12): roads, buildings, the
/// footprints of other orders, the columns the ditches lock, the stockpiles and the water of the step, with the same
/// threshold as <see cref="UnderwaterProcess"/>.</summary>
/// <remarks>The order that is closing has to have no footprint while this is read, or it would find itself.</remarks>
internal sealed class ClosingSurroundings(
    ITerrainReader terrain,
    IRoadFootprintReader roads,
    IStockpileObstacles obstacles,
    WorkOrders orders,
    Stockpiles stockpiles,
    IStockpileWater water,
    TerraformingParameters parameters) : IClosingSurroundings
{
    private readonly int _entersAtMm = UnderwaterProcess.EntersAtMm(stockpiles, parameters);

    public bool IsRoad(CellIndex cell) => roads.IsRoad(cell);

    // A column a ditch locks refuses the whole segment (TerrainEditor): a batter that reached it would be sent and
    // refused in every step, and closing has to end (rule 12).
    public bool IsOccupied(CellIndex cell) =>
        terrain.IsColumnLocked(cell) || IsRoad(cell) || obstacles.At(cell) != StockpileObstacle.None
        || orders.TryGetUnfinishedAt(cell, out _);

    public bool IsUnderWater(CellIndex cell) => water.DepthMm(cell) >= _entersAtMm;

    public bool HasWetStockpile(CellIndex cell) => stockpiles.Ids.Any(id =>
        stockpiles.TryGet(id, out var stockpile) && stockpile.IsWet && stockpile.Cells.Contains(cell));

    // All that is trodden goes away together, so the room is that of the others. A wet one is told as water.
    public bool CanEmptyUnder(IReadOnlySet<CellIndex> cells)
    {
        var all = stockpiles.Ids
            .Select(id => stockpiles.TryGet(id, out var stockpile) ? stockpile : default)
            .ToLookup(stockpile => stockpile.Cells.Any(cells.Contains));
        var toCarry = all[true].Where(stockpile => !stockpile.IsWet).Sum(stockpile => stockpiles.ContentOf(stockpile.Id));
        var room = all[false].Where(CanReceive)
            .Sum(stockpile => stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(stockpile.Id));

        return toCarry <= room;
    }

    // The same ones an emptying carries to.
    private bool CanReceive(Stockpile stockpile) =>
        stockpile is { IsPrepared: true, IsWet: false }
        && !stockpile.Cells.Any(cell => orders.TryGetUnfinishedAt(cell, out _));
}
