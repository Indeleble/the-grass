using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.World.Terraforming.CancelWorkOrderTests;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Giving up and reading the order of a road through its port (terraforming, rule 12; roads, rule 6).
public class RoadWorkOrdersCancelTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;

    [Fact]
    public void Reader_GivesNoWriteAccess()
    {
        Assert.True(typeof(IRoadWorkOrderReader).IsAssignableFrom(typeof(IRoadWorkOrders)));
        Assert.False(typeof(IOwnerWriteAccess).IsAssignableFrom(typeof(IRoadWorkOrderReader)));
    }

    [Fact]
    public void Cancel_AnOrderNotStarted_LeavesTheGroundAsItWas()
    {
        var game = new Game();
        var order = game.RoadOrder(Level(Cells(10, 10, 5), Ground - (2 * Metre)));

        game.Roads.Cancel(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.All(game.Segments(order), id => Assert.Equal(SegmentState.Cancelled, game.StateOf(id)));
        Assert.All(Cells(10, 10, 5), cell => Assert.Equal(Ground, game.Terrain.Surface(cell).Units));
    }

    [Fact]
    public void Cancel_AStartedOrder_KeepsWhatIsFinishedAndReturnsWhatWasReserved()
    {
        var game = new Game();
        var order = Started(game);

        game.Roads.Cancel(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.Equal(Ground - (2 * Metre), game.Terrain.Surface(Cell(10, 10)).Units);
        Assert.Equal(Ground, game.Terrain.Surface(Cell(40, 40)).Units);
        var (_, reserved, committed) = game.Stock();
        Assert.Equal((0L, 0L), (reserved, committed));
        Assert.All(game.Segments(order), id => Assert.Null(game.Orders.Segments.ReservationOf(id)));
    }

    [Fact]
    public void Cancel_ThroughThePort_HasTheEffectOfTheCommand()
    {
        var byPort = new Game();
        var byCommand = new Game();

        byPort.Roads.Cancel(Started(byPort));
        byCommand.Cancel(Started(byCommand));

        Assert.Equal(HashOf(byCommand), HashOf(byPort));
        Assert.Equal(byCommand.Stock(), byPort.Stock());
    }

    [Fact]
    public void Cancel_AnOrderThatCannotBeCancelled_ChangesNothing()
    {
        var game = new Game();
        var finished = game.RoadOrder(Level(Cells(10, 10, 1), Ground - Metre));
        game.Execute(finished);
        var cancelled = game.RoadOrder(Level(Cells(20, 20, 1), Ground - Metre));
        game.Roads.Cancel(cancelled);
        var blocked = game.RoadOrder(Level(Cells(30, 30, 1), Ground - Metre));
        Assert.True(game.Orders.TryMove(blocked, WorkOrderState.Blocked));
        var before = HashOf(game);

        foreach (var order in new[] { finished, cancelled, blocked, new WorkOrderId(99) })
        {
            Assert.False(game.Roads.CanCancel(order));
            Assert.Throws<InvalidOperationException>(() => game.Roads.Cancel(order));
        }

        Assert.Equal(before, HashOf(game));
    }

    [Fact]
    public void TryGetState_TellsHowFarAnOrderIs()
    {
        var game = new Game();
        var order = game.Orders.Create([Dig(Cells(10, 10, 1)), Dig(Cells(20, 20, 1))]);
        Assert.Equal(WorkOrderState.ConfirmedNotStarted, game.Roads.StateIn(order));
        Assert.True(game.Roads.CanCancel(order));

        game.Apply(game.Segments(order)[0]);
        Assert.Equal(WorkOrderState.Started, game.Roads.StateIn(order));
        Assert.True(game.Roads.CanCancel(order));

        game.Apply(game.Segments(order)[1]);
        Assert.Equal(WorkOrderState.Finished, game.Roads.StateIn(order));

        var other = game.RoadOrder(Level(Cells(30, 30, 1), Ground - Metre));
        Assert.True(game.Orders.TryMove(other, WorkOrderState.Blocked));
        Assert.Equal(WorkOrderState.Blocked, game.Roads.StateIn(other));

        var last = game.RoadOrder(Level(Cells(40, 40, 1), Ground - Metre));
        game.Roads.Cancel(last);
        Assert.Equal(WorkOrderState.Cancelled, game.Roads.StateIn(last));

        Assert.False(game.Roads.TryGetState(new WorkOrderId(99), out _));
    }

    [Fact]
    public void Cancel_TheOrderOfASegment_LeavesThoseOfTheOtherSegmentsOfItsRoad()
    {
        var game = new Game();
        var first = game.RoadOrder(Level(Cells(10, 10, 5), Ground - (2 * Metre)));
        var second = game.RoadOrder(Level(Cells(30, 30, 2), Ground + Metre));
        var states = game.Segments(second).Select(game.StateOf).ToArray();
        var work = game.Orders.WorkOf(second);

        game.Roads.Cancel(first);

        Assert.Equal(WorkOrderState.ConfirmedNotStarted, game.StateOf(second));
        Assert.Equal(states, game.Segments(second).Select(game.StateOf));
        Assert.Equal(work, game.Orders.WorkOf(second));
    }

    // An order of a road with its cut finished and the earth of its fill reserved.
    private static WorkOrderId Started(Game game)
    {
        var order = game.RoadOrder(
            [.. Level(Cells(10, 10, 5), Ground - (2 * Metre)), .. Level(Cells(40, 40, 2), Ground + Metre)]);
        game.ExecuteCuts(order);
        game.Reserve(order);
        Assert.Equal(WorkOrderState.Started, game.StateOf(order));
        Assert.NotEqual(0, game.Stock().Reserved);
        return order;
    }

    private static ulong HashOf(Game game)
    {
        var writer = new CanonicalWriter();
        game.Orders.WriteState(writer);
        return writer.ComputeHash();
    }
}

internal static class RoadWorkOrderReading
{
    public static WorkOrderState StateIn(this IRoadWorkOrderReader reader, WorkOrderId order)
    {
        Assert.True(reader.TryGetState(order, out var state));
        return state;
    }
}
