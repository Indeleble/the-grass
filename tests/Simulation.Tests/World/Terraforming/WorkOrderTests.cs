using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

using State = TheGrass.Simulation.World.Terraforming.SegmentState;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public sealed class WorkOrderTests
{
    private const WorkOrderState Confirmed = WorkOrderState.ConfirmedNotStarted;

    // How an order gets to each situation; "blocked" depends on where it came from.
    public enum Situation
    {
        Confirmed,
        Started,
        BlockedBeforeStarting,
        BlockedAfterStarting,
        Closing,
        Finished,
        Cancelled,
    }

    [Theory]
    [InlineData(Situation.Confirmed, WorkOrderState.Started, WorkOrderState.Blocked, WorkOrderState.Cancelled)]
    [InlineData(Situation.Started, WorkOrderState.Blocked, WorkOrderState.Closing)]
    [InlineData(Situation.BlockedBeforeStarting, Confirmed, WorkOrderState.Cancelled)]
    [InlineData(Situation.BlockedAfterStarting, WorkOrderState.Started, WorkOrderState.Closing)]
    [InlineData(Situation.Closing, WorkOrderState.Cancelled)]
    [InlineData(Situation.Finished)]
    [InlineData(Situation.Cancelled)]
    public void An_order_takes_only_the_transitions_of_its_table(Situation situation, params WorkOrderState[] allowed)
    {
        foreach (var to in Enum.GetValues<WorkOrderState>())
        {
            var (orders, id) = OrderIn(situation);
            var before = StateOf(orders, id);
            var hash = Hash(orders);

            var moved = orders.TryMove(id, to);

            // With its segment still pending, closing can end only after that segment does (below).
            var expected = allowed.Contains(to) && !(situation == Situation.Closing && to == WorkOrderState.Cancelled);
            Assert.Equal((to, expected), (to, moved));
            Assert.Equal(expected ? to : before, StateOf(orders, id));
            Assert.Equal(expected, hash != Hash(orders));
        }
    }

    [Theory]
    [InlineData(Situation.Started)]
    [InlineData(Situation.BlockedAfterStarting)]
    public void A_started_order_finishes_only_when_every_segment_has_finished(Situation situation)
    {
        var (orders, id) = OrderWith(SegmentTask.Cut, SegmentTask.Fill);
        Assert.True(orders.TryMove(id, WorkOrderState.Started));
        var segments = orders.Segments.Of(id).ToArray();
        Finish(orders, segments[0]);
        Assert.False(orders.TryMove(id, WorkOrderState.Finished));
        Finish(orders, segments[1]);

        if (situation == Situation.BlockedAfterStarting)
        {
            Assert.True(orders.TryMove(id, WorkOrderState.Blocked));
            Assert.False(orders.TryMove(id, WorkOrderState.Finished));
            Assert.True(orders.TryMove(id, WorkOrderState.Started));
        }

        Assert.True(orders.TryMove(id, WorkOrderState.Finished));
        Assert.Equal(WorkOrderState.Finished, StateOf(orders, id));
    }

    [Fact]
    public void A_closing_order_is_cancelled_when_every_segment_has_finished_or_been_abandoned()
    {
        var (orders, id) = OrderWith(SegmentTask.Cut, SegmentTask.Fill);
        var segments = orders.Segments.Of(id).ToArray();
        Assert.True(orders.TryMove(id, WorkOrderState.Started));
        Finish(orders, segments[0]);
        Assert.True(orders.TryMove(id, WorkOrderState.Closing));
        Assert.False(orders.TryMove(id, WorkOrderState.Cancelled));

        Assert.True(orders.TryMove(segments[1], State.Cancelled));

        Assert.True(orders.TryMove(id, WorkOrderState.Cancelled));
    }

    [Theory]
    [InlineData(SegmentTask.Cut, false)]
    [InlineData(SegmentTask.Cut, true)]
    [InlineData(SegmentTask.Fill, false)]
    [InlineData(SegmentTask.Fill, true)]
    [InlineData(SegmentTask.Wall, false)]
    [InlineData(SegmentTask.Emptying, false)]
    [InlineData(SegmentTask.Relocation, false)]
    public void A_segment_takes_only_the_transitions_of_its_table(SegmentTask task, bool isClosing)
    {
        var allowed = new HashSet<(State From, State To)>
        {
            (State.WaitingForEarth, State.Pending),
            (State.WaitingForMaterial, State.Pending),
            (State.Pending, State.InProgress),
            (State.Underwater, State.Pending),
            (State.InProgress, State.Finished),
            (State.Pending, State.Cancelled),
            (State.WaitingForEarth, State.Cancelled),
            (State.WaitingForMaterial, State.Cancelled),
            (State.InProgress, State.Cancelled),
            (State.Underwater, State.Cancelled),
        };
        if (task == SegmentTask.Fill && !isClosing)
        {
            allowed.Add((State.Pending, State.WaitingForEarth));
        }

        if (task == SegmentTask.Wall)
        {
            allowed.Add((State.Pending, State.WaitingForMaterial));

            // A finished wall with nothing done at its sides goes when its order is cancelled (rule 12).
            allowed.Add((State.Finished, State.Cancelled));
        }

        if (task is SegmentTask.Cut or SegmentTask.Emptying or SegmentTask.Relocation)
        {
            allowed.Add((State.Pending, State.Underwater));
            allowed.Add((State.InProgress, State.Underwater));
        }

        foreach (var from in Enum.GetValues<State>())
        {
            foreach (var to in Enum.GetValues<State>())
            {
                Assert.Equal(
                    (from, to, allowed.Contains((from, to))),
                    (from, to, SegmentTransitions.IsAllowed(from, to, task, isClosing)));
            }
        }
    }

    [Fact]
    public void Moving_a_segment_follows_its_table_and_enters_the_hash()
    {
        var (orders, id) = OrderWith(SegmentTask.Cut);
        var segment = orders.Segments.Of(id)[0];
        var hash = Hash(orders);

        Assert.False(orders.TryMove(segment, State.Finished));
        Assert.False(orders.TryMove(segment, State.WaitingForEarth));
        Assert.Equal(hash, Hash(orders));
        Assert.True(orders.TryMove(segment, State.Underwater));

        Assert.Equal(State.Underwater, SegmentOf(orders, segment).State);
        Assert.NotEqual(hash, Hash(orders));
    }

    [Fact]
    public void A_closing_segment_never_waits_for_earth_and_leaves_as_abandoned()
    {
        var (orders, id) = OrderIn(Situation.Closing);

        var fill = orders.AddClosingSegment(id, Definition(SegmentTask.Fill));
        var cut = orders.AddClosingSegment(id, Definition(SegmentTask.Cut));

        Assert.True(SegmentOf(orders, fill).IsClosing);
        Assert.False(orders.TryMove(fill, State.WaitingForEarth));
        Assert.True(orders.TryMove(cut, State.Underwater));
        Assert.True(orders.TryMove(cut, State.Cancelled));
    }

    [Theory]
    [InlineData(Situation.Confirmed)]
    [InlineData(Situation.Started)]
    [InlineData(Situation.Cancelled)]
    public void Only_a_closing_order_takes_closing_segments(Situation situation)
    {
        var (orders, id) = OrderIn(situation);
        var hash = Hash(orders);

        Assert.Throws<InvalidOperationException>(
            () => orders.AddClosingSegment(id, Definition(SegmentTask.Cut)));

        Assert.Equal(hash, Hash(orders));
    }

    [Fact]
    public void Identifiers_are_given_in_the_order_of_creation()
    {
        var orders = new WorkOrders();

        var first = orders.Create([Definition(SegmentTask.Cut), Definition(SegmentTask.Fill)]);
        var second = orders.Create([Definition(SegmentTask.Wall)]);

        Assert.Equal((1L, 2L), (first.Value, second.Value));
        Assert.Equal(2, orders.Count);
        Assert.Equal(3, orders.Segments.Count);
        Assert.Equal([1L, 2L], orders.Segments.Of(first).ToArray().Select(segment => segment.Value));
        Assert.Equal([3L], orders.Segments.Of(second).ToArray().Select(segment => segment.Value));
        Assert.Equal(
            new Segment(new SegmentId(2), first, SegmentTask.Fill, false, State.Pending, Definition(SegmentTask.Fill).Work),
            SegmentOf(orders, new SegmentId(2)));
    }

    [Fact]
    public void Segments_are_served_by_order_and_then_by_segment()
    {
        var orders = new WorkOrders();
        var first = orders.Create([Definition(SegmentTask.Cut)]);
        orders.Create([Definition(SegmentTask.Fill)]);
        orders.TryMove(first, WorkOrderState.Started);
        orders.TryMove(first, WorkOrderState.Closing);
        orders.AddClosingSegment(first, Definition(SegmentTask.Fill));
        var served = new List<SegmentId>();

        orders.AppendInServiceOrder(served);

        Assert.Equal([1L, 3L, 2L], served.Select(segment => segment.Value));
    }

    [Fact]
    public void The_same_history_gives_the_same_hash_and_each_difference_changes_it()
    {
        static ulong HashOf(SegmentTask task, long workMs)
        {
            var orders = new WorkOrders();
            orders.Create([new SegmentDefinition(task, new Duration(workMs))]);
            return Hash(orders);
        }

        Assert.Equal(HashOf(SegmentTask.Cut, 10), HashOf(SegmentTask.Cut, 10));
        Assert.NotEqual(HashOf(SegmentTask.Cut, 10), HashOf(SegmentTask.Fill, 10));
        Assert.NotEqual(HashOf(SegmentTask.Cut, 10), HashOf(SegmentTask.Cut, 11));
        Assert.NotEqual(Hash(new WorkOrders()), HashOf(SegmentTask.Cut, 10));
    }

    [Fact]
    public void Where_a_blocked_order_came_from_enters_the_hash()
    {
        var (beforeStarting, _) = OrderIn(Situation.BlockedBeforeStarting);
        var (afterStarting, _) = OrderIn(Situation.BlockedAfterStarting);

        Assert.NotEqual(Hash(beforeStarting), Hash(afterStarting));
    }

    [Fact]
    public void An_order_without_changes_is_finished_with_no_work()
    {
        var level = new Elevation(5);
        var plan = SegmentPlan.Of(
            new GridShape(16, 16, 16),
            TerraformingSamples.Parameters,
            [new PlannedCell(new CellIndex(3), level, level)]);
        var orders = new WorkOrders();

        var id = orders.Create([.. plan.Segments.Select(_ => Definition(SegmentTask.Cut))]);

        Assert.Equal(WorkOrderState.Finished, StateOf(orders, id));
        Assert.Equal(new Duration(0), orders.WorkOf(id));
        Assert.Equal(0, orders.Segments.Count);
    }

    [Fact]
    public void The_work_of_an_order_is_that_of_its_segments()
    {
        var orders = new WorkOrders();

        var id = orders.Create(
            [new SegmentDefinition(SegmentTask.Cut, new Duration(7)),
             new SegmentDefinition(SegmentTask.Fill, new Duration(5))]);

        Assert.Equal(new Duration(12), orders.WorkOf(id));
    }

    [Fact]
    public void An_unknown_identifier_moves_nothing()
    {
        var (orders, _) = OrderWith(SegmentTask.Cut);
        var hash = Hash(orders);

        Assert.False(orders.TryMove(new WorkOrderId(9), WorkOrderState.Started));
        Assert.False(orders.TryMove(new SegmentId(9), State.InProgress));
        Assert.False(orders.TryGetState(new WorkOrderId(9), out _));
        Assert.False(orders.Segments.TryGet(new SegmentId(9), out _));
        Assert.Equal(hash, Hash(orders));
    }

    private static SegmentDefinition Definition(SegmentTask task) => new(task, new Duration(1000));

    private static (WorkOrders Orders, WorkOrderId Id) OrderWith(params SegmentTask[] tasks)
    {
        var orders = new WorkOrders();
        return (orders, orders.Create([.. tasks.Select(Definition)]));
    }

    private static (WorkOrders Orders, WorkOrderId Id) OrderIn(Situation situation)
    {
        if (situation == Situation.Finished)
        {
            return OrderWith();
        }

        var (orders, id) = OrderWith(SegmentTask.Cut);
        WorkOrderState[] path = situation switch
        {
            Situation.Confirmed => [],
            Situation.Started => [WorkOrderState.Started],
            Situation.BlockedBeforeStarting => [WorkOrderState.Blocked],
            Situation.BlockedAfterStarting => [WorkOrderState.Started, WorkOrderState.Blocked],
            Situation.Closing => [WorkOrderState.Started, WorkOrderState.Closing],
            _ => [WorkOrderState.Cancelled],
        };
        foreach (var state in path)
        {
            Assert.True(orders.TryMove(id, state));
        }

        return (orders, id);
    }

    private static void Finish(WorkOrders orders, SegmentId segment)
    {
        Assert.True(orders.TryMove(segment, State.InProgress));
        Assert.True(orders.TryMove(segment, State.Finished));
    }

    private static WorkOrderState StateOf(WorkOrders orders, WorkOrderId id)
    {
        Assert.True(orders.TryGetState(id, out var state));
        return state;
    }

    private static Segment SegmentOf(WorkOrders orders, SegmentId id)
    {
        Assert.True(orders.Segments.TryGet(id, out var segment));
        return segment;
    }

    private static ulong Hash(WorkOrders orders) => new StateHasher([orders]).Compute().Total;
}
