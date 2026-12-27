using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b2: the fill of areas is evaluated and confirmed, and a pending plan with any sub-tool.
/// </summary>
public class TerrainPlanControllerFillTests
{
    private const int Centimetre = TerrainHarness.Metre / 100;
    private const int Ground = TerrainHarness.Ground;

    private readonly TerrainHarness _game = new(fill: true);

    public TerrainPlanControllerFillTests()
    {
        _game.ChooseSubTool(SubTool.Fill);
        _game.Publish();
    }

    private TerrainPlanController Controller => _game.Controller;

    // CA-H089b2-1: each area with its own level, and all of them one work order.
    [Fact]
    public void TwoAreas_AreSentAsOneFill_EachWithItsLevel()
    {
        _game.DrawArea();
        _game.DrawArea(z: 61);

        Controller.Frame();

        Assert.True(Controller.HasEvaluatedPlan);
        var sent = Send();
        var expected = _game.CommandOfAreas(
            (TerrainHarness.Square(), Ground + Centimetre),
            (TerrainHarness.Square(zMm: 61_000), Ground + (2 * Centimetre)));
        Assert.Single(_game.Inbox.Submitted);
        Assert.Equal(expected.Area.AsEnumerable(), sent.Area.AsEnumerable());
        Assert.Equal(expected.Fingerprint, sent.Fingerprint);
    }

    // CA-H089b2-2 (CA-18)
    [Fact]
    public void AFillAtTheLevelOfTheGround_ChangesNothing_AndIsNotSent()
    {
        _game.DrawArea(raise: 0);
        Controller.Frame();

        Controller.Confirm();
        Controller.Frame();

        var reason = Assert.Single(Controller.View!.Evaluation!.Parts.Single().Reasons);
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, reason.Code);
        Assert.Equal((ConfirmationResult.Problems, 1), (Controller.Outcome!.Result, Controller.Outcome.ProblemCount));
        Assert.Empty(_game.Inbox.Submitted);
    }

    // CA-H089b2-2 (CA-18)
    [Fact]
    public void AFillACentimetreOverTheGround_IsSent()
    {
        _game.DrawArea(raise: 1);

        var sent = Send();

        Assert.All(sent.Area, target => Assert.Equal(Ground + Centimetre, target.Target.Units));
        Assert.NotEmpty(sent.Area);
    }

    // CA-H089b2-3
    [Fact]
    public void AnAreaInProgressThatWouldNotBeKept_IsNotEvaluated()
    {
        _game.DrawArea();
        _game.Plan.PlacePoint(40, 81);
        _game.Plan.PlacePoint(50, 81);
        Controller.Frame();

        Assert.Single(Controller.View!.Evaluation!.Parts);
        Controller.Confirm();
        Controller.Frame();
        Assert.Equal(ConfirmationResult.Sent, Controller.Outcome!.Result);
        Assert.Single(_game.Inbox.Submitted);
    }

    // CA-H089b2-4: the centre of a large area is in a chunk that no side touches.
    [Fact]
    public void TheDeclaredRegion_HoldsTheInsideOfAnArea()
    {
        const int Side = 16;
        var shape = new GridShape(Side * TerrainHarness.ChunkSide, Side * TerrainHarness.ChunkSide, TerrainHarness.ChunkSide);
        var plan = new ToolPlan(1000);
        var selector = new ToolSelector(new ToolPlan(1000), plan, RoadToolInputTests.Profiles());
        selector.Select(ToolKind.Terrain);
        var options = selector.Options(ToolKind.Terrain);
        var trench = new TrenchOptions(plan, TrenchOptionsTests.Limits);
        var fill = new FillOptions(plan, TerrainHarness.FillLimits, _ => 100, () => options.SubTool);
        Assert.True(selector.SelectSubTool(3));
        var world = new TerrainToolWorld(
            new TerraformingPlanEvaluator(new SubstrateCatalogue([], [])), _ => null!, shape, 0)
        {
            NewExecutor = () => new InlinePreviewExecutor(),
        };
        var controller = new TerrainPlanController(
            new TerrainTool(plan, trench, options) { Fill = fill },
            new CaptureBuilder(shape, marginChunks: 0, fillDepths: 2),
            new OrderTracker(new TerrainHarness.FakeInbox()), world);
        plan.PlacePoint(20, 20);
        plan.PlacePoint(300, 20);
        plan.PlacePoint(300, 300);
        plan.PlacePoint(20, 300);
        plan.FinishStroke();

        var region = controller.DeclareRegion();

        Assert.Contains((5 * Side) + 5, region);
    }

    // CA-H089b2-6: class, level and size come back, and the sub-tool of the player stays.
    [Fact]
    public void ARejectedFill_ComesBackAsItWas_AndIsConfirmedAgainWithAnotherSubTool()
    {
        _game.DrawArea();
        _game.DrawArea(z: 61);
        var sent = Send();
        _game.ChooseSubTool(SubTool.Excavate);

        Reject(_game.Orders.Queued.Single().Ticket);

        Assert.Equal(
            [(SubTool.Fill, Ground + Centimetre), (SubTool.Fill, Ground + (2 * Centimetre))],
            _game.Plan.Strokes.Select(stroke => (stroke.SubTool!.Value, stroke.Level!.Value)));
        var again = Send();
        Assert.Equal(sent.Area.AsEnumerable(), again.Area.AsEnumerable());
        Assert.Equal(sent.Fingerprint, again.Fingerprint);
        Assert.Equal(SubTool.Excavate, _game.Selector.Options(ToolKind.Terrain).SubTool);
    }

    // CA-H089b2-7: of the same class, it is added as before.
    [Fact]
    public void ARejectedFill_WithAnotherFillInTheTool_IsAddedToIt()
    {
        _game.DrawArea();
        Send();
        var ticket = _game.Orders.Queued.Single().Ticket;
        _game.DrawArea(z: 61);

        Reject(ticket);

        Assert.Equal(2, _game.Plan.Strokes.Count);
    }

    // CA-H089b2-7: of another class it waits, and the reason is said at once.
    [Fact]
    public void ARejectedFill_WithATrenchInTheTool_WaitsWithoutMixing_AndSaysWhy()
    {
        var ticket = SendAFill();
        DrawATrench();

        Reject(ticket);

        Assert.Equal(SubTool.Excavate, Assert.Single(_game.Plan.Strokes).SubTool);
        Assert.Equal(
            (ConfirmationResult.Returned, WorkOrderRejections.OverlapsWorkOrder),
            (Controller.Outcome?.Result, Controller.Outcome?.Reason));
    }

    // CA-H089b2-7: it comes back once the plan in the tool is confirmed, discarded or undone.
    [Theory]
    [InlineData("confirmed")]
    [InlineData("discarded")]
    [InlineData("undone")]
    public void AWaitingPlan_ComesBackWhenTheToolIsEmpty(string how)
    {
        var ticket = SendAFill();
        DrawATrench();
        Reject(ticket);

        Empty(how);
        Controller.Frame();

        var back = Assert.Single(_game.Plan.Strokes);
        Assert.Equal((SubTool.Fill, Ground + Centimetre), (back.SubTool, back.Level));
        Assert.Equal(ConfirmationResult.Returned, Controller.Outcome?.Result);
    }

    // CA-H089b2-7: several that wait come back in the order they were applied, and none is lost.
    [Fact]
    public void SeveralWaitingPlans_ComeBackInTheOrderTheyWereApplied()
    {
        var first = SendAFill();
        _game.DrawArea(z: 61);
        Send();
        var second = _game.Orders.Queued[^1].Ticket;
        DrawATrench();
        Reject(first, second);

        Assert.True(_game.Plan.TryDiscard(confirmed: true));
        Controller.Frame();

        Assert.Equal([41_000, 61_000], _game.Plan.Strokes.Select(stroke => stroke.Points[0].Z));
    }

    // CA-H089b2-7: one of the class of the plan in the tool does not wait behind one of another class.
    [Fact]
    public void AWaitingPlanOfAnotherClass_DoesNotHoldBackOneOfTheSame()
    {
        _game.ChooseSubTool(SubTool.Excavate);
        DrawATrench();
        Send();
        var trench = _game.Orders.Queued.Single().Ticket;
        _game.ChooseSubTool(SubTool.Fill);
        _game.DrawArea();
        Send();
        var fill = _game.Orders.Queued[^1].Ticket;
        _game.DrawArea(z: 61);

        Reject(trench, fill);

        Assert.Equal([SubTool.Fill, SubTool.Fill], _game.Plan.Strokes.Select(stroke => stroke.SubTool!.Value));
        Assert.True(_game.Plan.TryDiscard(confirmed: true));
        Controller.Frame();
        Assert.Equal(SubTool.Excavate, Assert.Single(_game.Plan.Strokes).SubTool);
    }

    private CommandTicket SendAFill()
    {
        _game.DrawArea();
        Send();
        return _game.Orders.Queued.Single().Ticket;
    }

    private void DrawATrench()
    {
        _game.ChooseSubTool(SubTool.Excavate);
        _game.Draw(z: 101);
    }

    private void Empty(string how)
    {
        switch (how)
        {
            case "confirmed":
                Send();
                break;
            case "discarded":
                Assert.True(_game.Plan.TryDiscard(confirmed: true));
                break;
            default:
                while (_game.Plan.HasContent)
                {
                    _game.Plan.Undo();
                }

                break;
        }
    }

    private ConfirmWorkOrderCommand Send()
    {
        Controller.Frame();
        Controller.Confirm();
        Controller.Frame();
        return (ConfirmWorkOrderCommand)_game.Inbox.Submitted[^1];
    }

    private void Reject(params CommandTicket[] tickets)
    {
        foreach (var ticket in tickets)
        {
            _game.Outcomes.Add(new CommandOutcome(ticket, false, WorkOrderRejections.OverlapsWorkOrder, 0));
        }

        _game.Publish();
        Controller.Frame();
    }
}
