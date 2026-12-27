using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088e: the player can cancel the last terrain order, so that none is left with no way out.
/// </summary>
public class TerrainOrderCancelTests
{
    private const string Rejected = "tools.cancel.rejected";

    private readonly TerrainHarness _game = new();
    private readonly TerrainToolFeed _feed;

    public TerrainOrderCancelTests() => _feed = new TerrainToolFeed(_game.View, _game.Controller);

    [Fact]
    public void AnAcceptedConfirmation_CanBeCancelled()
    {
        Accept();

        Assert.True(_feed.CanCancel);
    }

    [Fact]
    public void WithNothingConfirmed_ThereIsNothingToCancel()
    {
        CreateOrder();
        _game.Publish();
        _feed.Frame(toolOpen: true);

        _feed.Cancel();

        Assert.False(_feed.CanCancel);
        Assert.Empty(_game.Inbox.Submitted);
    }

    [Fact]
    public void ARejectedConfirmation_LeavesTheOneAcceptedBefore()
    {
        var first = Accept();
        var ticket = Confirm();
        Answer(ticket, applied: false, WorkOrderRejections.OverlapsWorkOrder);

        _feed.Cancel();

        Assert.Equal(first, CancelSent().Order);
    }

    [Fact]
    public void TheLastAcceptedConfirmation_IsTheOneCancelled()
    {
        Accept();
        var second = Accept();

        _feed.Cancel();

        Assert.Equal(second, CancelSent().Order);
    }

    [Fact]
    public void WithAnotherOrderQueued_TheOneAcceptedBeforeCannotBeCancelled()
    {
        Accept();
        var ticket = Confirm();

        _feed.Cancel();

        Assert.False(_feed.CanCancel);
        Assert.DoesNotContain(_game.Inbox.Submitted, command => command is CancelWorkOrderCommand);
        Answer(ticket, applied: false, WorkOrderRejections.OverlapsWorkOrder);
        Assert.True(_feed.CanCancel);
    }

    [Fact]
    public void WhileAConfirmationIsRevalidated_TheOneAcceptedBeforeCannotBeCancelled()
    {
        Accept();
        DrawAndSee();
        _feed.Confirm();

        _feed.Cancel();

        Assert.False(_feed.CanCancel);
        Assert.DoesNotContain(_game.Inbox.Submitted, command => command is CancelWorkOrderCommand);
    }

    [Fact]
    public void AnOrderThatIsNoLongerUnfinished_CannotBeCancelled()
    {
        var order = Accept();
        Assert.True(_game.Works.TryMove(order, WorkOrderState.Cancelled));
        _game.Publish();

        Assert.True(_feed.Frame(toolOpen: true));
        _feed.Cancel();

        Assert.False(_feed.CanCancel);
        Assert.DoesNotContain(_game.Inbox.Submitted, command => command is CancelWorkOrderCommand);
    }

    [Fact]
    public void Cancel_SendsOneCommandWithAToolIdOfItsOwn()
    {
        var order = Accept();

        _feed.Cancel();
        _feed.Cancel();

        Assert.Equal(order, CancelSent().Order);
        Assert.Equal("terrain_cancel", Assert.Single(_game.Orders.Queued).Label.ToolId);
        Assert.False(_feed.CanCancel);
        Assert.True(_feed.Frame(toolOpen: true));
    }

    [Fact]
    public void WithTheToolClosed_NothingIsCancelled()
    {
        Accept();
        _feed.Frame(toolOpen: false);

        _feed.Cancel();

        Assert.False(_feed.CanCancel);
        Assert.DoesNotContain(_game.Inbox.Submitted, command => command is CancelWorkOrderCommand);
        _feed.Frame(toolOpen: true);
        Assert.True(_feed.CanCancel);
    }

    [Fact]
    public void ARejectedCancel_IsSaidInTheStatus()
    {
        RejectACancel();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal(Rejected, _feed.Status?.Value);
        Assert.False(_feed.Frame(toolOpen: true));
        Assert.Equal(Rejected, _feed.Status?.Value);
    }

    [Fact]
    public void TheRejectionOfACancel_GoesWithTheNextConfirmation()
    {
        RejectACancel();
        _feed.Frame(toolOpen: true);

        _feed.Confirm();

        Assert.NotEqual(Rejected, _feed.Status?.Value);
    }

    [Fact]
    public void TheRejectionOfACancel_GoesWithTheNextChangeOfThePlan()
    {
        RejectACancel();
        _feed.Frame(toolOpen: true);

        _game.Draw();
        _feed.Frame(toolOpen: true);

        Assert.NotEqual(Rejected, _feed.Status?.Value);
    }

    [Fact]
    public void TheRejectionOfACancelAskedBeforeAConfirmation_DoesNotHideItsReason()
    {
        Accept();
        _feed.Cancel();
        var cancel = Assert.Single(_game.Orders.Queued).Ticket;
        var confirmation = Confirm();

        _game.Outcomes.Add(new CommandOutcome(cancel, false, new ReasonCode(1), 0));
        Answer(confirmation, applied: false, WorkOrderRejections.OverlapsWorkOrder);

        Assert.Equal(
            TerrainRejectionTexts.Of(WorkOrderRejections.IdOf(WorkOrderRejections.OverlapsWorkOrder)!),
            _feed.Status);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void TheTextOfARejectedCancel_IsInEachLanguage(string language)
    {
        var text = LocaleData.Base().Translated[language].SingleOrDefault(entry => entry.Key == Rejected)?.Text;

        Assert.False(string.IsNullOrWhiteSpace(text), $"'{Rejected}' has no text in '{language}'.");
    }

    private void RejectACancel()
    {
        Accept();
        _feed.Cancel();
        var ticket = Assert.Single(_game.Orders.Queued).Ticket;
        _game.Outcomes.Add(new CommandOutcome(ticket, false, new ReasonCode(1), 0));
        _game.Publish();
    }

    private CancelWorkOrderCommand CancelSent() =>
        Assert.Single(_game.Inbox.Submitted.OfType<CancelWorkOrderCommand>());

    private WorkOrderId CreateOrder() => _game.Works.Create(
        [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(new CellIndex(1), new Elevation(0))])]);

    // Draws a trench, waits for its answer and confirms it, as the player does.
    private CommandTicket Confirm()
    {
        DrawAndSee();
        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        return _game.Orders.Queued[^1].Ticket;
    }

    private void DrawAndSee()
    {
        _game.Draw();
        _feed.Frame(toolOpen: true);
        _game.Publish();
        _feed.Frame(toolOpen: true);
        _feed.Frame(toolOpen: true);
    }

    private WorkOrderId Accept()
    {
        var ticket = Confirm();
        var order = CreateOrder();
        Answer(ticket, applied: true, ReasonCode.None, order.Value);
        return order;
    }

    // The owner answers in a publication, and the tool takes it in its frame.
    private void Answer(CommandTicket ticket, bool applied, ReasonCode reason, long result = 0)
    {
        _game.Outcomes.Add(new CommandOutcome(ticket, applied, reason, result));
        _game.Publish();
        _feed.Frame(toolOpen: true);
    }
}
