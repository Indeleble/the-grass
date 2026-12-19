using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.World.Terraforming.CancelWorkOrderTests;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// What a road reads of the order of one of its segments (terraforming, rules 9 and 11; roads, rule 6).
public class RoadWorkOrderFootprintTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;

    // CA-T041-1
    [Fact]
    public void TryGetFootprint_AnOrderThatCutsAndFills_GivesItsWholeFootprintBattersIncluded()
    {
        var game = new Game();
        var cut = Cells(10, 10, 5);
        var fill = Cells(40, 40, 2);
        var expected = game.Roads
            .Evaluate(new RoadGroupId(1), [.. Level(cut, Ground - (2 * Metre)), .. Level(fill, Ground + Metre)])
            .Footprint.Distinct().OrderBy(cell => cell.Value).ToArray();
        var order = game.RoadOrder([.. Level(cut, Ground - (2 * Metre)), .. Level(fill, Ground + Metre)]);

        var read = Read(game.Roads, order);

        Assert.True(expected.Length > cut.Length + fill.Length);
        Assert.Equal(expected, read.Footprint);
    }

    // CA-T041-1
    [Fact]
    public void TryGetFootprint_ACellHeldTwice_GivesItOnceAndInAscendingOrder()
    {
        var (orders, port) = Bare();
        var order = orders.Create([], [new CellIndex(9), new CellIndex(3), new CellIndex(9), new CellIndex(5)]);

        Assert.Equal([new CellIndex(3), new CellIndex(5), new CellIndex(9)], Read(port, order).Footprint);
    }

    // CA-T041-2
    [Fact]
    public void TryGetFootprint_CutsAndFills_GiveTheTargetOfEachCellInAscendingOrder()
    {
        var (orders, port) = Bare();
        var order = orders.Create([Define(SegmentTask.Fill, (8, 800), (2, 200)), Define(SegmentTask.Cut, (5, 500))]);

        Assert.Equal([Target(2, 200), Target(5, 500), Target(8, 800)], Read(port, order).TargetLevels);
    }

    // CA-T041-2
    [Fact]
    public void TryGetFootprint_ACellInSeveralSegments_TakesTheOneWithTheHigherId()
    {
        var (orders, port) = Bare();
        var order = orders.Create(
            [Define(SegmentTask.Cut, (4, 900), (6, 600)), Define(SegmentTask.Fill, (4, 100))]);

        Assert.Equal([Target(4, 100), Target(6, 600)], Read(port, order).TargetLevels);
    }

    // CA-T041-2
    [Fact]
    public void TryGetFootprint_TheSegmentsOfAnotherOrder_GiveNothing()
    {
        var (orders, port) = Bare();
        var order = orders.Create([Define(SegmentTask.Cut, (4, 400))]);
        orders.Create([Define(SegmentTask.Cut, (4, 999), (7, 700))]);

        Assert.Equal([Target(4, 400)], Read(port, order).TargetLevels);
    }

    // CA-T041-3
    [Theory]
    [InlineData(SegmentTask.Emptying)]
    [InlineData(SegmentTask.Wall)]
    [InlineData(SegmentTask.Relocation)]
    [InlineData(SegmentTask.Demolition)]
    public void TryGetFootprint_ASegmentThatIsNeitherCutNorFill_GivesNoLevels(SegmentTask task)
    {
        var (orders, port) = Bare();
        var order = orders.Create([Define(SegmentTask.Cut, (4, 400)), Define(task, (4, 999), (7, 700))]);

        Assert.Equal([Target(4, 400)], Read(port, order).TargetLevels);
    }

    // CA-T041-3
    [Theory]
    [InlineData(SegmentTask.Cut)]
    [InlineData(SegmentTask.Fill)]
    [InlineData(SegmentTask.Emptying)]
    public void TryGetFootprint_AClosingSegment_GivesNoLevels(SegmentTask task)
    {
        var (orders, port) = Bare();
        var order = orders.Create([Define(SegmentTask.Cut, (4, 400))]);
        Assert.True(orders.TryMove(order, WorkOrderState.Started));
        Assert.True(orders.TryMove(order, WorkOrderState.Closing));
        orders.AddClosingSegment(order, Define(task, (4, 999), (7, 700)));

        Assert.Equal([Target(4, 400)], Read(port, order).TargetLevels);
    }

    // CA-T041-4
    [Fact]
    public void TryGetFootprint_AnOrderThatDoesNotExist_IsFalse()
    {
        var (_, port) = Bare();

        Assert.False(port.TryGetFootprint(new WorkOrderId(99), out _));
    }

    // CA-T041-4
    [Fact]
    public void TryGetFootprint_AnOrderWithoutSegments_GivesItsFootprintAndNoLevels()
    {
        var (orders, port) = Bare();
        var order = orders.Create([], [new CellIndex(3), new CellIndex(4)]);

        var read = Read(port, order);

        Assert.Equal([new CellIndex(3), new CellIndex(4)], read.Footprint);
        Assert.Empty(read.TargetLevels);
    }

    // CA-T041-5
    [Fact]
    public void TryGetFootprint_AfterASaveAndALoad_GivesTheSame()
    {
        var (orders, port) = Bare();
        var order = orders.Create(
            [Define(SegmentTask.Cut, (4, 900), (6, 600)), Define(SegmentTask.Fill, (4, 100), (2, 200))],
            [new CellIndex(2), new CellIndex(4), new CellIndex(6), new CellIndex(7)]);
        var before = Read(port, order);
        var saved = new CanonicalWriter();
        orders.ExportState(saved);

        var (loaded, loadedPort) = Bare();
        loaded.ImportState(
            new CanonicalReader(saved.WrittenBytes.ToArray()), loaded.StateVersion, new EmptyContentContext());
        var after = Read(loadedPort, order);

        Assert.Equal([Target(2, 200), Target(4, 100), Target(6, 600)], after.TargetLevels);
        Assert.Equal(before.Footprint, after.Footprint);
        Assert.Equal(before.TargetLevels, after.TargetLevels);
    }

    // CA-T041-5
    [Fact]
    public void TryGetFootprint_Reading_DoesNotChangeTheHash()
    {
        var (orders, port) = Bare();
        var order = orders.Create(
            [Define(SegmentTask.Cut, (4, 900)), Define(SegmentTask.Fill, (4, 100))], [new CellIndex(4)]);
        var before = HashOf(orders);

        var read = Read(port, order);

        Assert.Equal([Target(4, 100)], read.TargetLevels);
        Assert.Equal(before, HashOf(orders));
    }

    private static RoadWorkOrderFootprint Read(RoadWorkOrders reader, WorkOrderId order)
    {
        Assert.True(reader.TryGetFootprint(order, out var footprint));
        return footprint!;
    }

    // Reading takes nothing but the orders.
    private static (WorkOrders Orders, RoadWorkOrders Port) Bare()
    {
        var orders = new WorkOrders(new WorkOrderSaveContent(ResourceFixtures.Catalogue(), [], []));
        return (orders, new RoadWorkOrders(null!, orders, null!));
    }

    private static SegmentDefinition Define(SegmentTask task, params (int Cell, int Units)[] cells) =>
        new(task, new Duration(1), [.. cells.Select(cell => Target(cell.Cell, cell.Units))]);

    private static TargetCell Target(int cell, int units) => new(new CellIndex(cell), new Elevation(units));

    private static ulong HashOf(WorkOrders orders)
    {
        var writer = new CanonicalWriter();
        orders.WriteState(writer);
        return writer.ComputeHash();
    }

    // The orders of these tests name no resource and no substrate.
    private sealed class EmptyContentContext : ILoadContext
    {
        public SaveHeader Header => throw new System.NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, System.Collections.Generic.IReadOnlyList<string> savedTextIds) =>
            [];
    }
}
