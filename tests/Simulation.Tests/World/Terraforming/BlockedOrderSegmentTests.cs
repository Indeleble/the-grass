using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>A blocked order does not advance: none of its segments starts or finishes (TD-459).</summary>
public sealed class BlockedOrderSegmentTests
{
    [Theory]
    [InlineData(SegmentState.InProgress, false)]
    [InlineData(SegmentState.WaitingForEarth, true)]
    [InlineData(SegmentState.Cancelled, true)]
    public void TryMove_APendingSegmentOfABlockedOrder_DoesNotStartTheWork(SegmentState to, bool moves)
    {
        var orders = new WorkOrders();
        var (order, segment) = OrderOfOneFill(orders);
        Assert.True(orders.TryMove(order, WorkOrderState.Blocked));

        Assert.Equal(moves, orders.TryMove(segment, to));
    }

    [Fact]
    public void TryMove_ASegmentUnderWayWhenItsOrderIsBlocked_FinishesOnlyOnceUnblocked()
    {
        var orders = new WorkOrders();
        var (order, segment) = OrderOfOneFill(orders);
        Assert.True(orders.TryMove(order, WorkOrderState.Started));
        Assert.True(orders.TryMove(segment, SegmentState.InProgress));
        Assert.True(orders.TryMove(order, WorkOrderState.Blocked));

        Assert.False(orders.TryMove(segment, SegmentState.Finished));
        Assert.True(orders.TryMove(order, WorkOrderState.Started));
        Assert.True(orders.TryMove(segment, SegmentState.Finished));
    }

    private static (WorkOrderId Order, SegmentId Segment) OrderOfOneFill(WorkOrders orders)
    {
        var order = orders.Create([new SegmentDefinition(
            SegmentTask.Fill, new Duration(1), [new TargetCell(new CellIndex(1), new Elevation(100))])]);
        return (order, orders.Segments.Of(order)[0]);
    }
}
