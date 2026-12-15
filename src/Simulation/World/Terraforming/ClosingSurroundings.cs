using System;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a closing finds around it in the real world (terraforming, rule 12): roads, buildings, the
/// footprints of other orders and the water of the step, with the same threshold as <see cref="UnderwaterProcess"/>.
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
    // A unit of measure, not balance: the hysteresis is in metres and the water in millimetres.
    private const double MillimetresPerMetre = 1000;

    private readonly int _entersAtMm =
        stockpiles.VisibleDepthMm + (int)Math.Round(parameters.UnderwaterHysteresisM * MillimetresPerMetre);

    public bool IsRoad(CellIndex cell) => roads.At(cell).Count > 0;

    public bool IsOccupied(CellIndex cell) =>
        IsRoad(cell) || obstacles.At(cell) != StockpileObstacle.None || orders.TryGetUnfinishedAt(cell, out _);

    public bool IsUnderWater(CellIndex cell) => water.DepthMm(cell) >= _entersAtMm;

    public bool HasWetStockpile(CellIndex cell) => stockpiles.Ids.Any(id =>
        stockpiles.TryGet(id, out var stockpile) && stockpile.IsWet && stockpile.Cells.Contains(cell));
}
