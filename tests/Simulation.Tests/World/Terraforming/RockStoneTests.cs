using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>The reference of the rock and the cut that gives stone to a wall (terraforming, rules 3, 7 and 9;
/// CA-46 and CA-46b without water).</summary>
public sealed class RockStoneTests
{
    private const int Side = 16;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const int InitialSurface = Ground + (3 * Metre);

    [Fact]
    public void ReferenceSurface_IsTheInitialOneAndNoWorkChangesIt()
    {
        var cell = new CellIndex(40);
        var terrain = Grid();
        var editor = new TerrainEditor(terrain);

        editor.Apply(TerrainEdit.Excavation(new[] { new CellThickness(cell, 2 * Metre) }));
        editor.Apply(TerrainEdit.Fill(new[] { new CellThickness(cell, 5 * Metre) }, 0, hasSoil: false));

        Assert.Equal(new Elevation(Ground), terrain.ReferenceSurface(cell));
        Assert.Equal(new Elevation(Ground + (6 * Metre)), terrain.Surface(cell));
    }

    // CA-46: the cut that gives the stone goes before the wall that waits for it.
    [Fact]
    public void ServiceOrder_TheCutOfStoneOfAnOrder_GoesBeforeItsWall()
    {
        var orders = new WorkOrders();
        var order = orders.Create([Segment(SegmentTask.Wall, 1), Segment(SegmentTask.Cut, 2)]);
        var (wall, cut) = (orders.Segments.Of(order)[0], orders.Segments.Of(order)[1]);

        var served = Served(orders, feedsWall: id => id == cut, waitsForStone: id => id == wall);

        Assert.Equal([cut, wall], served);
    }

    // CA-H049-3: only the wall that waits for stone goes after the cut that gives it.
    [Fact]
    public void ServiceOrder_AWallWithItsStone_GoesBeforeTheCutOfStone()
    {
        var orders = new WorkOrders();
        var order = orders.Create(
            [Segment(SegmentTask.Wall, 1), Segment(SegmentTask.Wall, 2), Segment(SegmentTask.Cut, 3)]);
        var (ready, waiting, cut) =
            (orders.Segments.Of(order)[0], orders.Segments.Of(order)[1], orders.Segments.Of(order)[2]);

        var served = Served(orders, feedsWall: id => id == cut, waitsForStone: id => id == waiting);

        Assert.Equal([ready, cut, waiting], served);
    }

    // CA-H049-3 in a batch: the walls with their stone of every part go before the cut of stone.
    [Fact]
    public void ServiceOrder_AWallWithItsStoneInABatch_GoesBeforeTheCutOfStone()
    {
        var orders = new WorkOrders();
        var first = orders.Create([Segment(SegmentTask.Wall, 1), Segment(SegmentTask.Cut, 2)]);
        var second = orders.Create([Segment(SegmentTask.Wall, 3), Segment(SegmentTask.Cut, 4)]);
        orders.JoinBatch([first, second]);
        var (waiting, plainCut) = (orders.Segments.Of(first)[0], orders.Segments.Of(first)[1]);
        var (ready, stoneCut) = (orders.Segments.Of(second)[0], orders.Segments.Of(second)[1]);

        var served = Served(orders, feedsWall: id => id == stoneCut, waitsForStone: id => id == waiting);

        Assert.Equal([ready, stoneCut, waiting, plainCut], served);
    }

    // CA-46: also when the cut is of another part of the same batch, which would otherwise come after the walls.
    [Fact]
    public void ServiceOrder_TheCutOfStoneOfABatch_GoesBeforeTheWallsOfEveryPart()
    {
        var orders = new WorkOrders();
        var first = orders.Create([Segment(SegmentTask.Cut, 1)]);
        var second = orders.Create([Segment(SegmentTask.Wall, 2), Segment(SegmentTask.Cut, 3)]);
        orders.JoinBatch([first, second]);
        var ownCut = orders.Segments.Of(first)[0];
        var wall = orders.Segments.Of(second)[0];
        var stoneCut = orders.Segments.Of(second)[1];

        var served = Served(orders, feedsWall: id => id == stoneCut, waitsForStone: id => id == wall);

        Assert.Equal([stoneCut, wall, ownCut], served);
    }

    // CA-46b without water: nothing else changes the order, and without a cut of stone the wall goes first.
    [Fact]
    public void ServiceOrder_WithoutACutOfStone_KeepsTheWallsFirst()
    {
        var orders = new WorkOrders();
        var first = orders.Create([Segment(SegmentTask.Cut, 1)]);
        var second = orders.Create([Segment(SegmentTask.Wall, 2), Segment(SegmentTask.Cut, 3)]);
        orders.JoinBatch([first, second]);

        var served = Served(orders, feedsWall: _ => false, waitsForStone: _ => false);

        var plain = new List<SegmentId>();
        orders.AppendInServiceOrder(plain);
        Assert.Equal(plain, served);
        Assert.Equal(SegmentTask.Wall, TaskOf(orders, served[0]));
    }

    // CA-H049-3: the emptyings are still served first, ahead of the walls and of the cut of stone.
    [Fact]
    public void ServiceOrder_AnEmptyingOfAnOrderWithAWaitingWall_GoesFirst()
    {
        var orders = new WorkOrders();
        var order = orders.Create([
            Segment(SegmentTask.Emptying, 1), Segment(SegmentTask.Wall, 2),
            Segment(SegmentTask.Wall, 3), Segment(SegmentTask.Cut, 4)]);
        var segments = orders.Segments.Of(order).ToArray();
        var (emptying, ready, waiting, cut) = (segments[0], segments[1], segments[2], segments[3]);

        var served = Served(orders, feedsWall: id => id == cut, waitsForStone: id => id == waiting);

        Assert.Equal([emptying, ready, cut, waiting], served);
    }

    // CA-H049-3 in a batch: the emptyings of every part go before the walls, whether or not one of them waits.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ServiceOrder_TheEmptyingsOfABatch_GoBeforeTheWallsOfEveryPart(bool isWaiting)
    {
        var orders = new WorkOrders();
        var first = orders.Create([Segment(SegmentTask.Emptying, 1), Segment(SegmentTask.Wall, 2)]);
        var second = orders.Create([Segment(SegmentTask.Emptying, 3), Segment(SegmentTask.Cut, 4)]);
        orders.JoinBatch([first, second]);
        var (emptying, wall) = (orders.Segments.Of(first)[0], orders.Segments.Of(first)[1]);
        var (otherEmptying, cut) = (orders.Segments.Of(second)[0], orders.Segments.Of(second)[1]);

        var served = Served(
            orders, feedsWall: id => isWaiting && id == cut, waitsForStone: id => isWaiting && id == wall);

        SegmentId[] expected = isWaiting
            ? [emptying, otherEmptying, cut, wall]
            : [emptying, otherEmptying, wall, cut];
        Assert.Equal(expected, served);
    }

    // The order is served in every step, so its cost grows with the orders and not with their square.
    [Fact]
    public void ServiceOrder_ReadsEachOrderAFewTimes_HoweverManyThereAre()
    {
        var orders = new WorkOrders();
        var ids = Enumerable.Range(1, 40).Select(x => orders.Create([Segment(SegmentTask.Wall, x)])).ToArray();
        orders.JoinBatch([ids[0], ids[39]]);
        var before = orders.OrdersReadByService;

        Served(orders, feedsWall: _ => false, waitsForStone: _ => true);

        Assert.InRange(orders.OrdersReadByService - before, orders.Count, 8 * orders.Count);
    }

    private static List<SegmentId> Served(
        WorkOrders orders, System.Func<SegmentId, bool> feedsWall, System.Func<SegmentId, bool> waitsForStone)
    {
        var served = new List<SegmentId>();
        orders.AppendInServiceOrder(served, feedsWall, waitsForStone);
        return served;
    }

    private static SegmentTask TaskOf(WorkOrders orders, SegmentId id)
    {
        Assert.True(orders.Segments.TryGet(id, out var segment));
        return segment.Task;
    }

    private static SegmentDefinition Segment(SegmentTask task, int x) => new(
        task, new TheGrass.ModApi.Numerics.Duration(1), [new TargetCell(new CellIndex(x), new Elevation(Ground))]);

    private static TerrainGrid Grid()
    {
        var count = Side * Side;
        var reference = Enumerable.Repeat(Ground, count).ToArray();
        return new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(Side, Side, chunkSideCells: 8),
            SubstrateIds = ["rock"],
            Surface = Enumerable.Repeat(InitialSurface, count).ToArray(),
            ReferenceSurface = reference,
            TopLayerSubstrate = new byte[count],
            BottomSubstrate = new byte[count],
            BottomTop = Enumerable.Repeat(Ground - Metre, count).ToArray(),
            Occupancy = new byte[count],
        });
    }
}
