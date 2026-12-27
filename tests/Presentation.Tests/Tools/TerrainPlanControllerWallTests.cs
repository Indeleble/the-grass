using System.Collections.Immutable;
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
    public void AWallPastTheTallestOfItsMaterial_SaysItIsTooHigh()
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
        DrawAWall();
        DrawAWall(z: 61);
        Wall.Raise();

        var plan = Controller.Assemble()!;

        Assert.Equal((2, Wall.Height), (plan.Strokes.Length, plan.WallHeight));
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

    // CA-H088d2-4
    [Fact]
    public void ARejectedWall_JoiningAWallInTheTool_KeepsTheHeightAndSubToolOfThePlayer()
    {
        DrawAWall();
        Wall.Raise();
        Send();
        var ticket = _game.Orders.Queued.Single().Ticket;
        DrawAWall(z: 61);
        Wall.Raise();
        var height = Wall.Height;
        _game.ChooseSubTool(SubTool.Excavate);

        Reject(ticket);

        Assert.Equal((2, height), (_game.Plan.Strokes.Count, Wall.Height));
        Assert.Equal(SubTool.Excavate, _game.Selector.Options(ToolKind.Terrain).SubTool);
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
