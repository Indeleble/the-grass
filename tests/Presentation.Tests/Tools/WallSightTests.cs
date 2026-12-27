using System;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088d3a: which elevation of a wall plan is shown, and with what class.</summary>
public class WallSightTests
{
    private const int SpacingMm = 2000;

    private static readonly PlanReason TooHigh =
        new(WorkOrderRejections.IdOf(WorkOrderRejections.WallTooHigh)!);

    private static readonly PlanReason Other =
        new(WorkOrderRejections.IdOf(WorkOrderRejections.NotOnMap)!);

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly WallOptions _wall;
    private readonly WallSight _sight;

    // How low the ground is seen up to x = 10 m: a test lowers it, as a work would.
    private float _drawnGroundM;

    public WallSightTests()
    {
        _selector = new ToolSelector(new ToolPlan(SpacingMm), _plan, RoadToolInputTests.Profiles());
        _selector.Select(ToolKind.Terrain);
        var options = _selector.Options(ToolKind.Terrain);
        var trench = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _wall = new WallOptions(_plan, WallOptionsTests.Limits, () => options.SubTool);
        options.SubTool = SubTool.Wall;

        // Flat up to x = 10 m and 4 m lower beyond: there the wall passes the 3 m of its material.
        var ground = new WallGround(
            point => point.X < 10 ? 0f : -4f, point => point.X < 10 ? _drawnGroundM : -4f);
        _sight = new WallSight(_selector, new TerrainTool(_plan, trench, options) { Wall = _wall }, ground);
    }

    // CA-H088d3-2
    [Fact]
    public void WithoutAWallPlan_TheElevationIsEmpty_AndGivenOnce()
    {
        Assert.Empty(_sight.TakeDrawing()!.Spans);
        Assert.Null(_sight.TakeDrawing());
        Assert.Null(_sight.TakeGhost(null));
    }

    // CA-H088d3-2
    [Fact]
    public void AWallPlan_GoesFromItsCrownToTheGround_AtTheHeightInForce()
    {
        Trace(2, 8);

        var span = Assert.Single(_sight.TakeDrawing()!.Spans);

        Assert.Equal(PlanMarkClass.Unknown, span.Class);
        Assert.All(span.Stations, station => Assert.Equal((0.25f, 0f), (station.CrownM, station.GroundM)));
        _wall.Raise();
        Assert.All(_sight.TakeDrawing()!.Spans[0].Stations, station => Assert.Equal(0.5f, station.CrownM));
    }

    // CA-H088d3-1: the crown is that of the first stroke, whatever ground the others start on.
    [Fact]
    public void StrokesFromDifferentGrounds_ShareTheCrownOfTheFirst()
    {
        Trace(2, 8);
        Trace(14, 18);

        var spans = _sight.TakeDrawing()!.Spans;

        Assert.Equal(2, spans.Length);
        Assert.All(spans.SelectMany(span => span.Stations), station => Assert.Equal(0.25f, station.CrownM));
        Assert.All(spans[1].Stations, station => Assert.Equal(-4f, station.GroundM));
    }

    // CA-H088d3-2
    [Fact]
    public void TheGhost_GoesUpToTheCursor_AndGoesWithIt()
    {
        _plan.PlacePoint(2, 5);

        var shown = _sight.TakeGhost(new Vector3(8f, 0f, 5f))!;

        Assert.Equal(8f, Assert.Single(shown.Spans).Stations[^1].Metres.X);
        Assert.Empty(_sight.TakeGhost(null)!.Spans);
        Assert.Null(_sight.TakeGhost(null));
    }

    // CA-H088d3-2: what is placed is told apart from the ghost, and moving the cursor gives only the ghost.
    [Fact]
    public void MovingTheCursor_GivesOnlyTheGhost()
    {
        Trace(2, 8);
        _plan.PlacePoint(2, 9);

        var placed = _sight.TakeDrawing()!;
        _sight.TakeGhost(new Vector3(6f, 0f, 9f));
        var ghost = _sight.TakeGhost(new Vector3(8f, 0f, 9f))!;

        Assert.Equal(5f, Assert.Single(placed.Spans).Stations[0].Metres.Y);
        Assert.Equal(9f, Assert.Single(ghost.Spans).Stations[0].Metres.Y);
        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H088d3-2
    [Fact]
    public void WhenNothingChanges_NothingIsGivenNorReserved()
    {
        _plan.PlacePoint(2, 5);
        var cursor = new Vector3(8f, 0f, 5f);
        _sight.TakeDrawing();
        _sight.TakeGhost(cursor);
        _sight.TakeDrawing();
        _sight.TakeGhost(cursor);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var drawing = _sight.TakeDrawing();
        var ghost = _sight.TakeGhost(cursor);
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Null(drawing);
        Assert.Null(ghost);
        Assert.Equal(0, reserved);
    }

    // CA-H088d3-2: a work may change the ground with the plan and the cursor as they were.
    [Fact]
    public void WhenTheGroundChanges_TheElevationAndTheGhostAreMeasuredAgain()
    {
        Trace(2, 8);
        _plan.PlacePoint(2, 9);
        var cursor = new Vector3(8f, 0f, 9f);
        _sight.TakeDrawing();
        _sight.TakeGhost(cursor);

        _drawnGroundM = -1f;
        _sight.Refresh();

        Assert.All(_sight.TakeDrawing()!.Spans[0].Stations, station => Assert.Equal(-1f, station.GroundM));
        Assert.All(_sight.TakeGhost(cursor)!.Spans[0].Stations, station => Assert.Equal(-1f, station.GroundM));
    }

    // CA-H088d3-2
    [Fact]
    public void WithNoToolOpen_TheElevationGoes()
    {
        Trace(2, 8);
        _sight.TakeDrawing();

        _selector.Exit();

        Assert.Empty(_sight.TakeDrawing()!.Spans);
    }

    // CA-H088d3-2, as the trench (story 096).
    [Fact]
    public void WithAnotherToolOpen_TheElevationIsPending_WithoutGhost()
    {
        Trace(2, 8);
        _plan.PlacePoint(2, 9);
        var cursor = new Vector3(8f, 0f, 9f);
        _sight.TakeDrawing();
        _sight.TakeGhost(cursor);

        _selector.Select(ToolKind.Roads);
        var faint = _sight.TakeDrawing()!;

        Assert.True(faint.IsPending);
        Assert.Single(faint.Spans);
        Assert.Empty(_sight.TakeGhost(cursor)!.Spans);
    }

    // CA-H088d3-2
    [Fact]
    public void WithAnotherSubTool_TheElevationStays_WithoutGhost()
    {
        Trace(2, 8);
        _plan.PlacePoint(2, 9);
        var cursor = new Vector3(8f, 0f, 9f);
        _sight.TakeDrawing();
        _sight.TakeGhost(cursor);

        Assert.True(_selector.SelectSubTool(2));

        var drawing = _sight.TakeDrawing()!;

        Assert.False(drawing.IsPending);
        Assert.Single(drawing.Spans);
        Assert.Empty(_sight.TakeGhost(cursor)!.Spans);
    }

    [Fact]
    public void AnExcavationPlan_HasNoElevation()
    {
        Assert.True(_selector.SelectSubTool(2));
        Trace(2, 8);

        Assert.Empty(_sight.TakeDrawing()!.Spans);
    }

    // CA-H088d3-3
    [Fact]
    public void ABuildableAnswer_GivesEveryPanelThatClass()
    {
        Trace(2, 8);
        Answer(PlanPartClass.Buildable);

        Assert.Equal(PlanMarkClass.Buildable, Assert.Single(_sight.TakeDrawing()!.Spans).Class);
    }

    // CA-H088d3-3
    [Fact]
    public void ARejectionForAnotherReason_PaintsTheWholeWall()
    {
        Trace(2, 14);
        Answer(PlanPartClass.NotBuildable, Other);

        Assert.Equal(
            [PlanMarkClass.NotBuildable, PlanMarkClass.NotBuildable],
            _sight.TakeDrawing()!.Spans.Select(span => span.Class));
    }

    // CA-H088d3-3 (D100)
    [Fact]
    public void WallTooHigh_PaintsOnlyThePanelsOverTheHeight()
    {
        Trace(2, 14);
        Answer(PlanPartClass.NotBuildable, TooHigh);

        Assert.Equal(
            [PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], _sight.TakeDrawing()!.Spans.Select(span => span.Class));
    }

    // CA-H088d3-3
    [Fact]
    public void WallTooHighWithAnotherReason_PaintsTheWholeWall()
    {
        Trace(2, 14);
        Answer(PlanPartClass.NotBuildable, TooHigh, Other);

        Assert.All(_sight.TakeDrawing()!.Spans, span => Assert.Equal(PlanMarkClass.NotBuildable, span.Class));
    }

    // An answer for the plan as it was says nothing of the plan as it is.
    [Fact]
    public void AnAnswerOfAnotherVersion_IsNotShown()
    {
        Trace(2, 8);
        Answer(PlanPartClass.Buildable);
        _wall.Raise();

        Assert.Equal(PlanMarkClass.Unknown, Assert.Single(_sight.TakeDrawing()!.Spans).Class);
    }

    [Fact]
    public void TheGhost_AlreadyMarksWhatPassesTheHeight()
    {
        _plan.PlacePoint(2, 5);

        var spans = _sight.TakeGhost(new Vector3(14f, 0f, 5f))!.Spans;

        Assert.Equal([PlanMarkClass.Unknown, PlanMarkClass.NotBuildable], spans.Select(span => span.Class));
    }

    // CA-H088d3-1: the ghost starts 4 m lower than the first stroke and keeps its crown.
    [Fact]
    public void TheGhost_KeepsTheCrownOfTheFirstStroke()
    {
        Trace(2, 8);
        _plan.PlacePoint(14, 9);

        var spans = _sight.TakeGhost(new Vector3(18f, 0f, 9f))!.Spans;

        Assert.All(spans.SelectMany(span => span.Stations), station => Assert.Equal(0.25f, station.CrownM));
    }

    private void Trace(int fromX, int toX)
    {
        _plan.PlacePoint(fromX, 5);
        _plan.PlacePoint(toX, 5);
        _plan.FinishStroke();
    }

    private void Answer(PlanPartClass partClass, params PlanReason[] reasons)
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(partClass, reasons);
        _sight.ShowResult(PreviewResult.Success("terrain", _plan.Version, 1, evaluation));
    }
}
