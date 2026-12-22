using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 009: what becomes of each order the player gave.</summary>
public class OrderTrackerTests
{
    private static readonly OrderLabel Road = new("road", 1);
    private static readonly OrderLabel Wall = new("wall", 2);
    private static readonly ReasonCode Blocked = new(3);

    private readonly FakeInbox _inbox = new();
    private readonly OrderTracker _tracker;

    public OrderTrackerTests() => _tracker = new OrderTracker(_inbox);

    // CA-H009-1
    [Fact]
    public void ASubmittedOrder_IsQueuedWithItsTicketAndItsLabel()
    {
        var ticket = _tracker.Submit(new Order(7), Road);

        Assert.Equal(new Order(7), Assert.Single(_inbox.Submitted));
        var queued = Assert.Single(_tracker.Queued);
        Assert.Equal(new TrackedOrder(ticket, Road, OrderState.Queued), queued);
    }

    // CA-H009-2
    [Fact]
    public void AnAcceptedOrder_IsAppliedWithItsValueAndLeavesTheQueue()
    {
        var ticket = _tracker.Submit(new Order(7), Road);

        Publish(new CommandOutcome(ticket, true, ReasonCode.None, 42));

        Assert.Empty(_tracker.Queued);
        Assert.Equal(
            [new TrackedOrder(ticket, Road, OrderState.Applied) { ResultValue = 42 }],
            _tracker.TakeSettled(Road.ToolId));
    }

    // CA-H009-2
    [Fact]
    public void ATurnedDownOrder_IsRejectedWithItsReason()
    {
        var ticket = _tracker.Submit(new Order(7), Road);

        Publish(new CommandOutcome(ticket, false, Blocked, 0));

        Assert.Empty(_tracker.Queued);
        Assert.Equal(
            [new TrackedOrder(ticket, Road, OrderState.Rejected) { Reason = Blocked }],
            _tracker.TakeSettled(Road.ToolId));
    }

    // CA-H009-3
    [Fact]
    public void AQueuedOrderThatIsWithdrawn_IsWithdrawn()
    {
        var ticket = _tracker.Submit(new Order(7), Road);

        Assert.True(_tracker.TryWithdraw(ticket));

        Assert.Equal([ticket], _inbox.AskedToWithdraw);
        Assert.Empty(_tracker.Queued);
        Assert.Equal([new TrackedOrder(ticket, Road, OrderState.Withdrawn)], _tracker.TakeSettled(Road.ToolId));
    }

    // CA-H009-3
    [Fact]
    public void AnOrderAlreadySealed_StaysQueuedAndSaysSo()
    {
        var ticket = _tracker.Submit(new Order(7), Road);
        _inbox.Sealed = true;

        Assert.False(_tracker.TryWithdraw(ticket));

        Assert.Equal(OrderState.Queued, Assert.Single(_tracker.Queued).State);
        Assert.Empty(_tracker.TakeSettled(Road.ToolId));
    }

    // CA-H009-4
    [Fact]
    public void SettledOrders_AreHandedToTheirToolOnceAndInTheOrderTheySettled()
    {
        var first = _tracker.Submit(new Order(1), Road);
        var other = _tracker.Submit(new Order(2), Wall);
        var second = _tracker.Submit(new Order(3), Road);

        // They apply in another order than they were given.
        Publish(
            new CommandOutcome(second, false, Blocked, 0),
            new CommandOutcome(other, false, Blocked, 0),
            new CommandOutcome(first, false, Blocked, 0));

        Assert.Equal([second, first], _tracker.TakeSettled(Road.ToolId).Select(order => order.Ticket));
        Assert.Empty(_tracker.TakeSettled(Road.ToolId));
        Assert.Equal([other], _tracker.TakeSettled(Wall.ToolId).Select(order => order.Ticket));
    }

    // Previa m-1: the tool asks every frame while an order is queued, which with the game paused can last a long time.
    [Fact]
    public void TakeSettled_WithAnOrderQueuedAndNoneSettled_AllocatesNothing()
    {
        _tracker.Submit(new Order(1), Road);
        _tracker.TakeSettled(Road.ToolId);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var taken = _tracker.TakeSettled(Road.ToolId);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(taken);
    }

    // CA-H009-5
    [Fact]
    public void TheOutcomeOfATicketThatIsNotFollowed_DoesNothing()
    {
        var ticket = _tracker.Submit(new Order(7), Road);

        Publish(new CommandOutcome(FakeInbox.TicketOf(99), true, ReasonCode.None, 1));

        Assert.Equal(ticket, Assert.Single(_tracker.Queued).Ticket);
        Assert.Empty(_tracker.TakeSettled(Road.ToolId));
    }

    // CA-H009-5
    [Fact]
    public void AnOrderThatIsNotFollowed_CannotBeWithdrawn()
    {
        Assert.False(_tracker.TryWithdraw(FakeInbox.TicketOf(99)));

        Assert.Empty(_inbox.AskedToWithdraw);
    }

    private void Publish(params CommandOutcome[] outcomes)
    {
        var registry = ViewFakes.Registry((in PublishContext _, PublicationWriter writer) =>
        {
            foreach (var outcome in outcomes)
            {
                writer.AddEvent(in outcome);
            }
        });
        registry.Publish(ViewFakes.ContextOf(1));
        var publication = ViewFakes.Take(registry.View);
        _tracker.Read(publication);
        registry.View.Release(publication);
    }

    private readonly record struct Order(int Value);

    private sealed class FakeInbox : IPlayerCommandInbox
    {
        public List<object> Submitted { get; } = [];

        public List<CommandTicket> AskedToWithdraw { get; } = [];

        public bool Sealed { get; set; }

        public int QueuedCount => Submitted.Count;

        public static CommandTicket TicketOf(long sequence) => new(CommandOrigin.Player, default, sequence);

        public CommandTicket Submit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Submitted.Add(command);
            return TicketOf(Submitted.Count);
        }

        public IPlayerCommandBatch BeginBatch() => throw new NotSupportedException();

        public bool TryWithdraw(CommandTicket ticket)
        {
            AskedToWithdraw.Add(ticket);
            return !Sealed;
        }
    }
}
