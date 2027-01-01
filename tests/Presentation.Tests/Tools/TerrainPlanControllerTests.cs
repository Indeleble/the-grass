using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088b: the trench from the points of the plan to the command of the owner.</summary>
public partial class TerrainPlanControllerTests
{
    private const long HourMs = 3_600_000;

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

    // CA-H106-2: a world says where its queries run; no thread is taken by default.
    [Fact]
    public void AWorldWithNoExecutor_IsRefused()
    {
        var world = new TerrainToolWorld(
            new TerraformingPlanEvaluator(new SubstrateCatalogue([], [])), _ => null!, TerrainHarness.Shape, 0);
        var plan = new ToolPlan(1000);
        var options = new ToolSelector(new ToolPlan(1000), plan, RoadToolInputTests.Profiles()).Options(ToolKind.Terrain);
        var tool = new TerrainTool(plan, new TrenchOptions(plan, TrenchOptionsTests.Limits), options);

        var refused = Assert.Throws<ArgumentException>(() => new TerrainPlanController(
            tool, new CaptureBuilder(TerrainHarness.Shape, marginChunks: 0, fillDepths: 2),
            new OrderTracker(new TerrainHarness.FakeInbox()), world));

        Assert.Equal("world", refused.ParamName);
    }

    // A long diagonal declares the chunks along it, not the whole box between its ends.
    [Fact]
    public void TheDeclaredRegion_OfALongDiagonal_FollowsTheTrench()
    {
        const int Side = 16;
        var shape = new GridShape(Side * TerrainHarness.ChunkSide, Side * TerrainHarness.ChunkSide, TerrainHarness.ChunkSide);
        var plan = new ToolPlan(1000);
        var selector = new ToolSelector(new ToolPlan(1000), plan, RoadToolInputTests.Profiles());
        selector.Select(ToolKind.Terrain);
        var tool = new TerrainTool(plan, new TrenchOptions(plan, TrenchOptionsTests.Limits), selector.Options(ToolKind.Terrain));
        var world = new TerrainToolWorld(
            new TerraformingPlanEvaluator(new SubstrateCatalogue([], [])), _ => null!, shape, 0)
        {
            NewExecutor = () => new InlinePreviewExecutor(),
        };
        var controller = new TerrainPlanController(
            tool, new CaptureBuilder(shape, marginChunks: 0, fillDepths: 2), new OrderTracker(new TerrainHarness.FakeInbox()), world);
        plan.PlacePoint(2, 2);
        plan.PlacePoint(500, 500);
        plan.FinishStroke();

        var region = controller.DeclareRegion();

        // The chunks the diagonal crosses, and at most those that touch it at a corner.
        Assert.All(region, chunk => Assert.InRange(Math.Abs((chunk % Side) - (chunk / Side)), 0, 1));
        Assert.All(Enumerable.Range(0, Side), along => Assert.Contains((along * Side) + along, region));
    }

    // A bank is read as far as it may run: a trench two metres from the border of its chunk, with banks of up to
    // 50 m, reads ground two chunks away, beyond the margin of the region.
    [Fact]
    public void TheDeclaredRegion_HoldsTheLongestBatter()
    {
        var game = new TerrainHarness(batterReachM: 50);
        game.Draw(fromX: 52);

        Assert.Contains(7, game.Controller.DeclareRegion());
    }

    // A wide band reaches chunks its axis does not: 6 m from the next row of chunks, with 10 m of half width.
    [Fact]
    public void TheDeclaredRegion_CoversTheWidthOfTheBand()
    {
        var (plan, trench, controller) = RegionScene();
        for (var i = 0; i < 9; i++)
        {
            trench.Widen();
        }

        plan.PlacePoint(40, 58);
        plan.PlacePoint(50, 58);
        plan.FinishStroke();

        Assert.Contains(9, controller.DeclareRegion());
    }

    // A polyline needs two points: the first click is not yet a plan that digs nothing.
    [Fact]
    public void AStrokeOfOnePoint_IsNotEvaluated()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);

        Controller.Frame();

        Assert.False(Controller.HasEvaluatedPlan);
        Assert.Null(Controller.View);
    }

    // CA-H089b2-5: the button acts on the plan that is seen, whatever the sub-tool.
    [Fact]
    public void WithAnotherSubTool_ThePlanIsStillEvaluated_AndConfirmSendsIt()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();

        _game.ChooseSubTool(SubTool.Fill);
        Controller.Frame();

        Assert.True(Controller.HasEvaluatedPlan);
        Controller.Confirm();
        Controller.Frame();
        Assert.Single(_game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.Sent, Controller.Outcome!.Result);
    }

    // CA-H089b2-5: ending the stroke in progress is a new version of the plan, which is asked about.
    [Fact]
    public void LeavingWithAStrokeInProgress_AsksAgain_ForTheVersionItIsNow()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Controller.Frame();
        var asked = Controller.View!;

        _game.ChooseSubTool(SubTool.Fill);
        Controller.Frame();

        Assert.True(_game.Plan.Version > asked.Version);
        Assert.Equal(_game.Plan.Version, Controller.View?.Version);
    }

    // CA-H089b2-5: a plan changed with another sub-tool chosen is asked about too.
    [Fact]
    public void ChangedWithAnotherSubTool_IsAskedAgain()
    {
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.ChooseSubTool(SubTool.Fill);

        _game.Draw(z: 61);
        Controller.Frame();

        Assert.Equal(2, Controller.View?.Evaluation!.Parts.Count);
    }

    // CA-H096-2: an answer on its way when the player leaves is taken by the frame of a closed tool.
    [Fact]
    public void AnAnswerThatArrivesWithTheToolClosed_IsKeptForTheDrawing()
    {
        var game = new TerrainHarness(holdTheView: true);
        game.Publish();
        game.Draw();
        game.Controller.Frame();
        Assert.Null(game.Controller.View);

        game.Selector.Select(ToolKind.Roads);
        game.FinishTheHeldQuery();
        game.Controller.PollConfirmation();

        Assert.NotNull(game.Controller.View);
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

    // CA-H104-1 and 3: only the room in the stockpiles changes, and with it the hours of preparing them. The work shown
    // includes them, and the trench is confirmed all the same.
    [Theory]
    [InlineData(8, 16)]
    [InlineData(0, 8)]
    [InlineData(8, 0)]
    public void Confirm_WhenOnlyThePreparationOfStockpilesChanged_Sends(int seenHours, int nowHours)
    {
        _game.Order = Order(workHours: 1, seenHours);
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        var shown = Controller.View!.Evaluation!.Costs
            .Single(cost => cost.ItemId == TerraformingPlanEvaluator.WorkCost).Amount;
        _game.Order = Order(workHours: 1, nowHours);

        Controller.Confirm();
        Controller.Frame();

        Assert.Single(_game.Inbox.Submitted);
        Assert.Equal((1 + seenHours) * HourMs, shown);
    }

    // CA-H104-2: the rest of the work changes.
    [Fact]
    public void Confirm_WhenTheRestOfTheWorkChanged_SendsNothing()
    {
        _game.Order = Order(workHours: 1, preparationHours: 8);
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.Order = Order(workHours: 2, preparationHours: 8);

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.Differs, Controller.Outcome!.Result);
    }

    // CA-H104-2: the volume changes with the same work and footprint, here of earth to fill, which no cost totals.
    [Fact]
    public void Confirm_WhenOnlyAVolumeChanged_SendsNothing()
    {
        _game.Order = Order(workHours: 1, preparationHours: 0, fillMetres: 1);
        _game.Publish();
        _game.Draw();
        Controller.Frame();
        _game.Order = Order(workHours: 1, preparationHours: 0, fillMetres: 2);

        Controller.Confirm();
        Controller.Frame();

        Assert.Empty(_game.Inbox.Submitted);
        Assert.Equal(ConfirmationResult.Differs, Controller.Outcome!.Result);
    }

    // An order that fills one cell of the trench and prepares automatic stockpiles for so many hours.
    private static WorkOrderEvaluation Order(int workHours, int preparationHours, int fillMetres = 1)
    {
        const int Cell = (20 * 4 * TerrainHarness.ChunkSide) + 20;
        var preparation = new Duration(preparationHours * HourMs);
        var filled = new TargetCell(new CellIndex(Cell), new Elevation(TerrainHarness.Ground + (fillMetres * TerrainHarness.Metre)));
        List<SegmentDefinition> segments =
            [new(SegmentTask.Fill, new Duration(workHours * HourMs), [filled])];
        if (preparationHours > 0)
        {
            segments.Add(new(SegmentTask.Relocation, preparation));
        }

        return new(ReasonCode.None, [filled.Cell], segments, []) { StockpilePreparation = preparation };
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
        _game.Trench.Widen();
        _game.Trench.Deepen();
        _game.Draw();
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
