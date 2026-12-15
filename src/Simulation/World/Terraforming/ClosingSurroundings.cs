using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a closing finds around it in the real world (terraforming, rule 12): roads, buildings, the
/// footprints of other orders and the water of the step, with the same threshold as <see cref="UnderwaterProcess"/>.
/// A stockpile is not in the way, as the closing empties it (rule 5), unless what it holds fits in no other.
/// </summary>
/// <remarks>The order that is closing has to have no footprint while this is read, or it would find itself.</remarks>
internal sealed class ClosingSurroundings(
    IRoadFootprintReader roads,
    IStockpileObstacles obstacles,
    WorkOrders orders,
    Stockpiles stockpiles,
    IStockpileWater water,
    TerraformingParameters parameters) : IClosingSurroundings
{
    private readonly int _entersAtMm = UnderwaterProcess.EntersAtMm(stockpiles, parameters);

    public bool IsRoad(CellIndex cell) => roads.At(cell).Count > 0;

    public bool IsOccupied(CellIndex cell) =>
        IsRoad(cell)
        || obstacles.At(cell) != StockpileObstacle.None
        || orders.TryGetUnfinishedAt(cell, out _)
        || stockpiles.Ids.Any(id => HasNowhereToEmpty(id, cell));

    public bool IsUnderWater(CellIndex cell) => water.DepthMm(cell) >= _entersAtMm;

    public bool HasWetStockpile(CellIndex cell) => stockpiles.Ids.Any(id =>
        stockpiles.TryGet(id, out var stockpile) && stockpile.IsWet && stockpile.Cells.Contains(cell));

    // An emptying with no room elsewhere stays pending, and a closing has to end. A wet one is told as water.
    private bool HasNowhereToEmpty(StockpileId id, CellIndex cell) =>
        stockpiles.TryGet(id, out var stockpile)
        && !stockpile.IsWet
        && stockpile.Cells.Contains(cell)
        && stockpiles.ContentOf(id) > RoomOutside(id);

    private long RoomOutside(StockpileId source) => stockpiles.Ids
        .Where(id => id != source && CanReceive(id))
        .Sum(id => stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(id));

    // The same ones an emptying carries to.
    private bool CanReceive(StockpileId id) =>
        stockpiles.TryGet(id, out var other)
        && other is { IsPrepared: true, IsWet: false }
        && !other.Cells.Any(at => orders.TryGetUnfinishedAt(at, out _));
}
