using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 117: the lines of the queued trenches, for their mark in the world.</summary>
public class TerrainToolFeedQueueTests
{
    private readonly TerrainHarness _game = new(fill: true);
    private readonly TerrainToolFeed _feed;

    public TerrainToolFeedQueueTests()
    {
        _feed = new TerrainToolFeed(_game.View, _game.Controller);
        _feed.SetInterest(new TheGrass.Simulation.Publication.ViewInterest([], NeedsFullSnapshot: true));
        _game.PublishFull();
        TakeAll();
    }

    [Fact]
    public void WithNothingConfirmed_ThereAreNoQueuedLines()
    {
        Assert.Empty(_feed.QueuedAxes());
    }

    [Fact]
    public void AConfirmedPlan_GivesTheLineOfEachStrokeInMetres_AndChangesTheVersion()
    {
        var empty = _feed.QueuedVersion;

        Confirm(() =>
        {
            _game.Draw();
            _game.Draw(fromX: 40, z: 49);
        });

        Assert.NotEqual(empty, _feed.QueuedVersion);
        var lines = Assert.Single(_feed.QueuedAxes());
        Assert.Equal(2, lines.Count);
        Assert.Equal(new Vector2[] { new(40, 41), new(50, 41) }, lines[0]);
        Assert.Equal(new Vector2[] { new(40, 49), new(50, 49) }, lines[1]);
    }

    [Fact]
    public void WithTheToolClosed_TheQueuedLinesAreStillGiven()
    {
        Confirm(() => _game.Draw());

        _feed.Frame(toolOpen: false);

        Assert.Single(_feed.QueuedAxes());
    }

    [Fact]
    public void AStrokeOfASinglePoint_IsLeftOut()
    {
        Confirm(() =>
        {
            _game.Draw();
            _game.Plan.PlacePoint(44, 49);
            _game.Plan.FinishStroke();
        });

        Assert.Single(Assert.Single(_feed.QueuedAxes()));
    }

    // CA-H089b2-8: an area is marked with its closed outline, a trench with its open line.
    [Fact]
    public void AQueuedArea_GivesItsClosedOutline()
    {
        _game.ChooseSubTool(SubTool.Fill);

        Confirm(() => _game.DrawArea());

        Assert.Equal(
            new Vector2[] { new(40, 41), new(50, 41), new(50, 51), new(40, 51), new(40, 41) },
            Assert.Single(Assert.Single(_feed.QueuedAxes())));
    }

    // Applied, or turned down: in both cases the order leaves the queue.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnOrderThatLeavesTheQueue_ChangesTheVersion_AndIsNoLongerGiven(bool applied)
    {
        Confirm(() => _game.Draw());
        var queued = _feed.QueuedVersion;
        var ticket = Assert.Single(_game.Orders.Queued).Ticket;

        _game.Outcomes.Add(new CommandOutcome(
            ticket, applied, applied ? ReasonCode.None : WorkOrderRejections.OverlapsWorkOrder, 1));
        _game.PublishStep();
        TakeAll();
        _feed.Frame(toolOpen: false);

        Assert.NotEqual(queued, _feed.QueuedVersion);
        Assert.Empty(_feed.QueuedAxes());
    }

    [Fact]
    public void AWithdrawnOrder_ChangesTheVersion_AndIsNoLongerGiven()
    {
        Confirm(() => _game.Draw());
        var queued = _feed.QueuedVersion;
        _game.Inbox.Withdrawable = true;

        Assert.True(_game.Orders.TryWithdraw(Assert.Single(_game.Orders.Queued).Ticket));
        _feed.Frame(toolOpen: false);

        Assert.NotEqual(queued, _feed.QueuedVersion);
        Assert.Empty(_feed.QueuedAxes());
    }

    private void Confirm(System.Action draw)
    {
        draw();
        _feed.Frame(toolOpen: true);
        _game.PublishStep();
        TakeAll();
        _feed.Frame(toolOpen: true);
        _feed.Frame(toolOpen: true);
        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        Assert.Single(_game.Orders.Queued);
    }

    private void TakeAll()
    {
        while (_feed.TryTakeNext(out var publication))
        {
            _game.Capture.Apply(publication);
            _feed.Release(publication);
        }
    }
}
