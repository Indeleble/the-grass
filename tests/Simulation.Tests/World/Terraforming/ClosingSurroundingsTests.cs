using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>What a closing finds of another order that is not finished beside it (terraforming, rule 12).
/// </summary>
public sealed class ClosingSurroundingsTests
{
    private static readonly CellIndex OfTheOther = new(1);
    private static readonly CellIndex Free = new(2);
    private static readonly CellIndex Trodden = new(10);

    private readonly WorkOrders _orders = new();
    private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);

    [Fact]
    public void IsOccupied_TheFootprintOfAnotherUnfinishedOrder_IsTrueOnlyThere()
    {
        OtherOrderOn(OfTheOther);
        var around = Around(SurplusDoubles.Empty(_resources));

        Assert.True(around.IsOccupied(OfTheOther));
        Assert.False(around.IsOccupied(Free));
    }

    [Fact]
    public void IsOccupied_TheFootprintOfAnOrderThatHasEnded_IsFalse()
    {
        var other = OtherOrderOn(OfTheOther);

        Assert.True(_orders.TryMove(other, WorkOrderState.Cancelled));

        Assert.False(Around(SurplusDoubles.Empty(_resources)).IsOccupied(OfTheOther));
    }

    // What is trodden cannot be carried to a stockpile that another order is going to work on.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void CanEmptyUnder_TheOnlyReceiverUnderAnotherUnfinishedOrder_HasNoRoom(bool isUnderTheOther, bool expected)
    {
        var storage = new StorageSites(_resources);
        var stockpiles = SurplusDoubles.Empty(_resources);
        var trodden = Prepared(stockpiles, storage, Trodden);
        Prepared(stockpiles, storage, OfTheOther);
        stockpiles.TryGet(trodden, out var held);
        storage.Enter(held.Site, Lot.Create(
            SurplusDoubles.Catalogue, "earth", 1_000, [("substrate", "silt"), ("soil", "without")]));
        if (isUnderTheOther)
        {
            OtherOrderOn(OfTheOther);
        }

        Assert.Equal(expected, Around(stockpiles).CanEmptyUnder(new HashSet<CellIndex> { Trodden }));
    }

    private static StockpileId Prepared(Stockpiles stockpiles, StorageSites storage, CellIndex cell)
    {
        var id = stockpiles.Add([cell], storage.Create());
        stockpiles.MarkPrepared(id);
        return id;
    }

    private WorkOrderId OtherOrderOn(CellIndex cell) => _orders.Create(
        [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(cell, new Elevation(0))])],
        [cell]);

    private ClosingSurroundings Around(Stockpiles stockpiles) => new(
        FlatGround(), new NoRoads(), new NoObstacles(), _orders, stockpiles, new Dry(), TerraformingSamples.Parameters);

    // Nothing on it locks a column.
    private static TerrainGrid FlatGround()
    {
        var level = new int[16 * 16];
        return new(new InitialTerrain
        {
            Shape = new GridShape(16, 16, chunkSideCells: 16),
            SubstrateIds = ["silt"],
            Surface = level,
            ReferenceSurface = level,
            TopLayerSubstrate = new byte[16 * 16],
            BottomSubstrate = new byte[16 * 16],
            BottomTop = level,
            Occupancy = new byte[16 * 16],
        });
    }

    private sealed class NoRoads : IRoadFootprintReader
    {
        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => [];
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class Dry : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => 0;
    }
}
