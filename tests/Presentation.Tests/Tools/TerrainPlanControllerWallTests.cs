using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088d2: a free wall from the points of the plan to the command of the owner.</summary>
public class TerrainPlanControllerWallTests
{
    private readonly TerrainHarness _game = new(fill: true, wall: true);

    public TerrainPlanControllerWallTests()
    {
        _game.ChooseSubTool(SubTool.Wall);
        _game.Publish();
    }

    private TerrainPlanController Controller => _game.Controller;

    private WallOptions Wall => _game.Wall!;

    // CA-H088d2-1
    [Fact]
    public void TheClicks_AreAnOpenLine_AndThePlanIsAFreeWall()
    {
        DrawAWall();
        Wall.Raise();

        var plan = Controller.Assemble()!;

        Assert.Equal((TerraformingAction.FreeWall, TerraformingForm.Line), (plan.Action, plan.Form));
        Assert.Equal((Wall.Material, Wall.Height), (plan.WallMaterial, plan.WallHeight));
        var stroke = Assert.Single(plan.Strokes);
        Assert.Equal((GridResolve.CellSizeMm, 0), (stroke.WidthMm, stroke.Level));
        Assert.Equal(TerrainHarness.Stroke(), stroke.Points.AsEnumerable());
    }

    // CA-H088d2-2
    [Fact]
    public void TheReasonWallTooHigh_IsShownWithItsText()
    {
        _game.Order = TerrainHarness.Answer(WorkOrderRejections.WallTooHigh);
        DrawAWall();

        Controller.Frame();

        var reason = Assert.Single(Controller.View!.Evaluation!.Parts.Single().Reasons);
        Assert.Equal("wall_too_high", reason.Code);
        Assert.Equal("tools.terrain_reason.wall_too_high", TerrainRejectionTexts.Of(reason.Code).Value);
    }

    // CA-H088d2-2: one height for the whole wall, also for the strokes already placed.
    [Fact]
    public void TheHeight_IsThatOfEveryStroke_AlsoThoseAlreadyPlaced()
    {
        // The second stroke is over ground two metres lower, so a crown of its own would show.
        foreach (var x in Enumerable.Range(20, 6))
        {
            _game.Hollow.Add((x, 30));
        }

        _game.Publish();
        DrawAWall();
        DrawAWall(z: 61);
        Wall.Raise();

        var walls = Send().Walls.AsEnumerable().ToList();

        Assert.True(walls.Count > 1);
        var crown = Assert.Single(walls.Select(wall => wall.FlatCrown).Distinct());
        Assert.Equal(TerrainHarness.Ground + Wall.Height, crown!.Value.Units);
    }

    // CA-H088d2-3
    [Fact]
    public void AWall_WithAnotherSubToolChosen_IsStillEvaluatedAndSentAsAWall()
    {
        DrawAWall();
        _game.ChooseSubTool(SubTool.Excavate);

        Assert.Equal(SubTool.Wall, Controller.PlanSubTool);
        var sent = Send();

        Assert.Equal(_game.CommandOfWall(Wall, TerrainHarness.Stroke()).Fingerprint, sent.Fingerprint);
    }

    // CA-H088d2-3
    [Fact]
    public void ATrench_WithWallChosen_IsStillATrench()
    {
        _game.ChooseSubTool(SubTool.Excavate);
        _game.Draw();
        _game.ChooseSubTool(SubTool.Wall);

        Assert.Equal(SubTool.Excavate, Controller.PlanSubTool);
        Assert.Equal(TerraformingAction.Excavate, Controller.Assemble()!.Action);
    }

    // CA-H088d2-3
    [Fact]
    public void AnEmptyPlan_IsOfTheSubToolChosen()
    {
        Assert.Equal(SubTool.Wall, Controller.PlanSubTool);
        _game.ChooseSubTool(SubTool.Fill);
        Assert.Equal(SubTool.Fill, Controller.PlanSubTool);
    }

    // CA-H088d2-6
    [Fact]
    public void TheCommandSent_IsThatOfWhatWasEvaluated()
    {
        DrawAWall();
        Wall.Raise();

        var sent = Send();

        var expected = _game.CommandOfWall(Wall, TerrainHarness.Stroke());
        Assert.Equal(ConfirmationResult.Sent, Controller.Outcome!.Result);
        Assert.Equal(expected.Fingerprint, sent.Fingerprint);
        Assert.Equal(expected.Walls.AsEnumerable().Count(), sent.Walls.AsEnumerable().Count());
        Assert.NotEmpty(sent.Walls.AsEnumerable());
    }

    // CA-H088d2-4
    [Fact]
    public void ARejectedWall_ComingBackAlone_RecoversItsHeightAndChoosesWall()
    {
        DrawAWall();
        Wall.Raise();
        Wall.Raise();
        var height = Wall.Height;
        var sent = Send();
        var ticket = _game.Orders.Queued.Single().Ticket;
        _game.ChooseSubTool(SubTool.Excavate);
        Wall.Lower();

        Reject(ticket);

        Assert.Equal((SubTool.Wall, height), (Controller.PlanSubTool, Wall.Height));
        Assert.Equal(SubTool.Wall, _game.Selector.Options(ToolKind.Terrain).SubTool);
        Assert.Equal(sent.Fingerprint, Send().Fingerprint);
    }

    // CA-H088d2b-3: a wall has one height, so one that comes back does not join the wall of the player.
    [Fact]
    public void ARejectedWall_WaitsWhileThePlayerHasAWall_AndThenComesBackWithItsHeight()
    {
        DrawAWall();
        Wall.Raise();
        var sentHeight = Wall.Height;
        Send();
        var ticket = _game.Orders.Queued.Single().Ticket;
        DrawAWall(z: 61);
        Wall.Raise();
        var height = Wall.Height;

        Reject(ticket);

        Assert.Equal((1, height), (_game.Plan.Strokes.Count, Wall.Height));
        Assert.True(_game.Plan.TryDiscard(confirmed: true));
        Controller.Frame();
        Assert.Equal((1, sentHeight), (_game.Plan.Strokes.Count, Wall.Height));
    }

    // CA-H088d2b-3
    [Fact]
    public void TwoRejectedWalls_ComeBackOneByOne_EachWithItsHeight()
    {
        DrawAWall();
        Wall.Raise();
        var first = Wall.Height;
        Send();
        var firstTicket = _game.Orders.Queued.Single().Ticket;
        Wall.Raise();
        var second = Wall.Height;
        DrawAWall(z: 61);
        Send();
        var secondTicket = _game.Orders.Queued[^1].Ticket;

        _game.Outcomes.Add(new CommandOutcome(firstTicket, false, WorkOrderRejections.OverlapsWorkOrder, 0));
        Reject(secondTicket);

        Assert.Equal((1, first), (_game.Plan.Strokes.Count, Wall.Height));
        Assert.True(_game.Plan.TryDiscard(confirmed: true));
        Controller.Frame();
        Assert.Equal((1, second), (_game.Plan.Strokes.Count, Wall.Height));
    }

    // CA-H088d2b-1: the plan that came back, undone and done again.
    [Fact]
    public void ARejectedWall_UndoneAndRedone_KeepsTheHeightItWasSentWith()
    {
        DrawAWall();
        Wall.Raise();
        var height = Wall.Height;
        Send();
        Reject(_game.Orders.Queued.Single().Ticket);

        _game.Plan.Undo();
        Wall.Raise();
        _game.Plan.Redo();

        Assert.Equal((1, height), (_game.Plan.Strokes.Count, Wall.Height));
    }

    // CA-H088d2-4: of another class it waits, and recovers its height when the tool is empty.
    [Fact]
    public void ARejectedWall_WaitingForATrench_ComesBackWithItsHeight()
    {
        DrawAWall();
        Wall.Raise();
        var height = Wall.Height;
        Send();
        var ticket = _game.Orders.Queued.Single().Ticket;
        Wall.Lower();
        _game.ChooseSubTool(SubTool.Excavate);
        _game.Draw(z: 101);
        Reject(ticket);

        Assert.True(_game.Plan.TryDiscard(confirmed: true));
        Controller.Frame();

        Assert.Equal((SubTool.Wall, height), (Controller.PlanSubTool, Wall.Height));
        Assert.Equal(SubTool.Wall, _game.Selector.Options(ToolKind.Terrain).SubTool);
    }

    private void DrawAWall(double z = 41)
    {
        _game.Plan.PlacePoint(40, z);
        _game.Plan.PlacePoint(50, z);
        _game.Plan.FinishStroke();
    }

    private ConfirmWorkOrderCommand Send()
    {
        Controller.Frame();
        Controller.Confirm();
        Controller.Frame();
        return (ConfirmWorkOrderCommand)_game.Inbox.Submitted[^1];
    }

    private void Reject(CommandTicket ticket)
    {
        _game.Outcomes.Add(new CommandOutcome(ticket, false, WorkOrderRejections.OverlapsWorkOrder, 0));
        _game.Publish();
        Controller.Frame();
    }
}
