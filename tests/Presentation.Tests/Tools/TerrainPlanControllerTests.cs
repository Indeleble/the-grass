using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088b: the trench from the points of the plan to the command of the owner.</summary>
public class TerrainPlanControllerTests
{
    private readonly TerrainHarness _game = new();

    private TerrainPlanController Controller => _game.Controller;

    [Fact]
    public void EveryStroke_AlsoTheOneInProgress_IsAPartOfTheEvaluatedPlan()
    {
        _game.Publish();
        _game.Draw();
        _game.Plan.PlacePoint(40, 51);
        _game.Plan.PlacePoint(50, 51);

        Controller.Frame();

        Assert.Equal(2, Controller.View!.Evaluation!.Parts.Count);
    }

    // A polyline needs two points: the first click is not yet a plan that digs nothing.
    // A bank is read as far as it may run: a trench two metres from the border of its chunk, with banks of up to
    // 50 m, reads ground two chunks away, beyond the margin of the region.
    [Fact]
    public void TheDeclaredRegion_HoldsTheLongestBatter()
    {
        var game = new TerrainHarness(batterReachM: 50);
        game.Draw(fromX: 52);

        Assert.Contains(7, game.Controller.DeclareRegion());
    }

    [Fact]
    public void AStrokeOfOnePoint_IsNotEvaluated()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);

        Controller.Frame();

        Assert.False(Controller.HasEvaluatedPlan);
        Assert.Null(Controller.View);
    }

    [Fact]
    public void WithAnotherSubTool_ThereIsNoPlan_AndConfirmSendsNothing()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        Assert.NotNull(Controller.View);

        _game.ChooseSubTool(SubTool.Fill);
        Controller.Frame();
        Controller.Confirm();
        Controller.Frame();

        Assert.Null(Controller.View);
        Assert.Null(Controller.Outcome);
        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal(PlanState.Planned, _game.Plan.State);
    }

    // CA-14 (terrain): the literal command of the revalidated capture, here over ground that rose one metre.
    [Fact]
    public void Confirm_APlanWithNoProblems_SendsTheCommandOfTheRevalidatedCapture()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.Level += TerrainHarness.Metre;
        _game.Publish();

        Controller.Confirm();
        Controller.Frame();

        var sent = Assert.IsType<ConfirmWorkOrderCommand>(Assert.Single(_game.Inbox.Submitted));
        var expected = _game.CommandOf(TerrainHarness.Stroke());
        Assert.NotEmpty(sent.Area);
        Assert.Equal(expected.Area.AsEnumerable(), sent.Area.AsEnumerable());
        Assert.All(sent.Area, target => Assert.Equal(TerrainHarness.Ground, target.Target.Units));
        Assert.Empty(sent.Walls);
        Assert.Empty(sent.Batch);
        Assert.Equal(TerrainPlanController.ToolId, Assert.Single(_game.Orders.Queued).Label.ToolId);
        Assert.Equal((PlanState.Empty, ConfirmationResult.Sent), (_game.Plan.State, Controller.Outcome!.Result));
    }

    // CA-H105-1: the order changes between the view and the confirmation in a way no part or cost shows, so it is
    // not what the player saw and nothing is sent.
    [Fact]
    public void Confirm_WhenOnlyTheOrderChanged_SendsNothing_AndSaysSo()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.Order = new(ReasonCode.None, [new CellIndex(0)], [], []);

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.Differs, Controller.Outcome!.Result);
        Assert.Equal(PlanState.Planned, _game.Plan.State);
    }

    // Story 093b: the command carries the fingerprint of the order, so that the owner can turn it down.
    [Fact]
    public void Confirm_SendsTheFingerprintOfTheOrder()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();

        Controller.Confirm();
        Controller.Frame();

        var sent = Assert.IsType<ConfirmWorkOrderCommand>(Assert.Single(_game.Inbox.Submitted));
        Assert.True(sent.Fingerprint.IsValid);
        Assert.Equal(_game.CommandOf(TerrainHarness.Stroke()).Fingerprint, sent.Fingerprint);
    }

    [Fact]
    public void Confirm_WithAStrokeInProgress_FinishesItAndSendsIt()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Controller.Frame();

        Controller.Confirm();
        Controller.Frame();

        Assert.Single(_game.Inbox.Submitted);
        Assert.Equal(PlanState.Empty, _game.Plan.State);
    }

    [Fact]
    public void Confirm_WithThePlanInRed_SendsNothing_AndSaysWhere()
    {
        _game.Order = TerrainHarness.Answer(WorkOrderRejections.OverlapsWorkOrder);
        _game.Publish();
        _game.Draw();
        Controller.Frame();

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal((ConfirmationResult.Problems, 1), (Controller.Outcome!.Result, Controller.Outcome.ProblemCount));
        Assert.Equal(TerrainHarness.Stroke()[0], Controller.Outcome.Position);
    }

    // CA-15: the class of the part changes between the view and the confirmation.
    [Fact]
    public void Confirm_WhenTheClassOfAPartChanged_SendsNothing_AndSaysSo()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.Order = TerrainHarness.Answer(WorkOrderRejections.OverlapsWorkOrder);

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal((ConfirmationResult.Differs, 0), (Controller.Outcome!.Result, Controller.Outcome.PartIndex));
        Assert.Equal(PlanState.Planned, _game.Plan.State);
    }

    // CA-15: the code changes, here a warning that was not there.
    [Fact]
    public void Confirm_WhenAPartHasANewCode_SendsNothing()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.Hollow.Add((22, 20));
        _game.Publish();

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.Differs, Controller.Outcome!.Result);
    }

    // CA-17b: only the number inside the warning changes.
    [Fact]
    public void Confirm_WhenOnlyTheNumberOfAReasonChanged_Sends()
    {
        _game.Hollow.Add((22, 20));
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        var seen = Assert.Single(Controller.View!.Evaluation!.Parts.Single().Reasons).Parameters.ToArray();
        _game.Hollow.Add((23, 20));
        _game.Publish();

        Controller.Confirm();
        Controller.Frame();

        Assert.Single(_game.Inbox.Submitted);
        Assert.NotEmpty(seen);
    }

    // CA-15c
    [Fact]
    public void Confirm_WhileTheViewIsCalculating_SendsNothing()
    {
        var game = new TerrainHarness(holdTheView: true);
        game.Publish();
        game.Draw();
        game.Controller.Frame();

        game.Controller.Confirm();
        game.Controller.Frame();

        Assert.Empty(game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.NotSeen, game.Controller.Outcome!.Result);
    }

    // CA-15c
    [Fact]
    public void Confirm_WithAFailingQuery_SendsNothing_AndTheSummarySaysItCouldNotBeChecked()
    {
        _game.Broken = true;
        _game.Publish();
        _game.Draw();
        Controller.Frame();

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.QueryFailed, Controller.Outcome!.Result);
        Assert.True(PlanSummary.Of(Controller.View!).QueryFailed);
    }

    // Rule 9: the next trench starts with the last width and depth, confirmed or discarded.
    [Fact]
    public void AfterConfirmingAndAfterDiscarding_TheNextTrenchKeepsTheOptions()
    {
        _game.Publish();
        _game.Draw();
        _game.Trench.Widen();
        _game.Trench.Deepen();
        Controller.Frame();

        Controller.Confirm();
        Controller.Frame();
        _game.Draw();
        Controller.Frame();
        Assert.True(_game.Plan.TryDiscard(confirmed: true));

        Assert.Single(_game.Inbox.Submitted);
        Assert.Equal((4_000, 12_500), (_game.Trench.WidthMm, _game.Trench.Depth));
        var sent = (ConfirmWorkOrderCommand)_game.Inbox.Submitted[0];
        Assert.All(sent.Area, target => Assert.Equal(TerrainHarness.Ground - 12_500, target.Target.Units));
    }

    // CA-19
    [Fact]
    public void AnOrderRejected_GivesThePlanBackToTheTool()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        Controller.Confirm();
        Controller.Frame();
        var ticket = Assert.Single(_game.Orders.Queued).Ticket;

        _game.Outcomes.Add(new CommandOutcome(ticket, false, WorkOrderRejections.OverlapsWorkOrder, 0));
        _game.Publish();
        Controller.Frame();

        Assert.Equal(TerrainHarness.Stroke()[0], Assert.Single(_game.Plan.Strokes).Points[0]);
        Assert.Empty(Controller.Queued);
        Assert.Equal(
            (ConfirmationResult.Returned, WorkOrderRejections.OverlapsWorkOrder),
            (Controller.Outcome!.Result, Controller.Outcome.Reason));
    }
}
