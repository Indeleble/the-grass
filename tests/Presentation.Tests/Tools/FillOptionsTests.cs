using System;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b1: each stroke knows its sub-tool, and the level of the fill.</summary>
public class FillOptionsTests
{
    private const int Metre = 10_000; // units of Elevation
    private const int Step = Metre / 4;
    private const int Start = 120 * Metre;

    private static readonly (double X, double Z)[] Square = [(0, 0), (10, 0), (10, 10), (0, 10)];

    private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
    private readonly TrenchOptions _trench;
    private readonly FillOptions _fill;

    private SubTool _active = SubTool.Fill;
    private double _groundM = 120;

    public FillOptionsTests()
    {
        _trench = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _fill = new FillOptions(
            _plan, new FillLimits(HeightStepM: 0.25, MinAreaM2: 4, MinWidthM: 2), _ => _groundM, () => _active);
    }

    // CA-H089b1-1
    [Fact]
    public void AStroke_KeepsTheSubToolOfItsFirstPoint_ThroughEverythingThatMovesIt()
    {
        Draw(Square);
        Assert.Equal(SubTool.Fill, _plan.CurrentPlanStroke!.SubTool);

        _plan.FinishStroke();
        var finished = Assert.Single(_plan.Strokes);
        Assert.Equal(SubTool.Fill, finished.SubTool);
        Assert.Equal(SubTool.Fill, finished.Reversed().SubTool);

        _plan.Reopen(finished, StrokeEnd.Start);
        Assert.Equal(SubTool.Fill, _plan.CurrentPlanStroke!.SubTool);

        _plan.Undo();
        _plan.Undo();
        Assert.Equal(SubTool.Fill, _plan.CurrentPlanStroke!.SubTool);
        _plan.Redo();
        Assert.Equal(SubTool.Fill, Assert.Single(_plan.Strokes).SubTool);

        _plan.TryDiscard(confirmed: true);
        _plan.Return([finished]);
        Assert.Equal((SubTool.Fill, finished.Level), (_plan.SubTool, Assert.Single(_plan.Strokes).Level));
    }

    // CA-H089b1-2
    [Theory]
    [InlineData(SubTool.Excavate, SubTool.Fill)]
    [InlineData(SubTool.Fill, SubTool.Excavate)]
    public void APlanWithContent_TakesNoPointOfAnotherSubTool(SubTool first, SubTool other)
    {
        Assert.Null(_plan.SubTool);
        _active = first;
        Draw(Square);
        _plan.FinishStroke();
        Assert.Equal(first, _plan.SubTool);
        var version = _plan.Version;

        _active = other;
        var reason = _plan.PlacePoint(30, 30);

        Assert.Equal(ToolPlan.OtherSubToolReason, reason);
        Assert.Equal((version, 0), (_plan.Version, _plan.CurrentStroke.Count));
    }

    // CA-H089b1-3 (M8)
    [Fact]
    public void ATrenchUndoneToNothing_LetsAFillStart_AndForgetsWhatCouldBeRedone()
    {
        DrawTrenchAndUndoIt();

        Assert.Null(_plan.PlacePoint(30, 30));

        Assert.Equal((SubTool.Fill, false), (_plan.SubTool, _plan.CanRedo));
    }

    // CA-H089b1-3 (M8)
    [Fact]
    public void ATrenchUndoneAndRedoneWithFillChosen_ComesBackAsATrench()
    {
        DrawTrenchAndUndoIt();

        _plan.Redo();
        _plan.Redo();

        var stroke = _plan.CurrentPlanStroke!;
        Assert.Equal((SubTool.Excavate, new StrokeSize(2_000, Metre)), (stroke.SubTool, stroke.Size));
        Assert.Null(stroke.Level);
    }

    // CA-H089b1-4
    [Fact]
    public void AFillStroke_HasNoSize_AndItsLevelNeverCutsIt()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);

        _fill.Raise();
        _plan.PlacePoint(10, 10);

        Assert.Empty(_plan.Strokes);
        Assert.Null(_plan.CurrentPlanStroke!.Size);
        Assert.Equal((3, Start + Step), (_plan.CurrentStroke.Count, _plan.CurrentPlanStroke.Level));
    }

    // CA-H089b1-5
    [Theory]
    [InlineData(120.004, 1_200_000)]
    [InlineData(120.006, 1_200_100)]
    [InlineData(-0.006, -100)]
    public void TheFirstVertex_PutsTheLevelOfTheGround_ToTheCentimetre(double groundM, int level)
    {
        _groundM = groundM;
        Assert.Null(_fill.Level);

        _plan.PlacePoint(0, 0);

        Assert.Equal(level, _fill.Level);
    }

    // CA-H089b1-5
    [Fact]
    public void UndoingTheFirstVertex_TakesTheLevelAway_AndRedoingBringsItBack()
    {
        _plan.PlacePoint(0, 0);
        _groundM = 90;

        _plan.Undo();
        Assert.Null(_fill.Level);
        _plan.Redo();

        Assert.Equal(Start, _fill.Level);
    }

    // CA-H089b1-5: the back chain takes the vertex from under a change of level, which comes back with it.
    [Fact]
    public void SteppingBackAVertexAndRedoingIt_KeepsTheLevelItHad()
    {
        _plan.PlacePoint(0, 0);
        _fill.Raise();

        _plan.TryStepBack();
        Assert.Null(_fill.Level);
        _plan.Redo();

        Assert.Equal(Start + Step, _fill.Level);
    }

    // CA-H089b1-5 and CA-H089b1-7
    [Fact]
    public void TheNextArea_StartsAtTheLevelInForce_AndAFinishedOneKeepsItsOwn()
    {
        Draw(Square);
        _fill.Raise();
        _plan.FinishStroke();
        _groundM = 90;

        _plan.PlacePoint(30, 30);
        _fill.Raise();

        Assert.Equal(Start + Step, Assert.Single(_plan.Strokes).Level);
        Assert.Equal(Start + (2 * Step), _plan.CurrentPlanStroke!.Level);
    }

    // CA-H089b1-7: an area opened again keeps its level until it is changed.
    [Fact]
    public void AReopenedArea_KeepsItsLevel()
    {
        Draw(Square);
        _plan.FinishStroke();
        _plan.PlacePoint(30, 30);
        _fill.Raise();
        _plan.TryStepBack();

        _plan.Reopen(_plan.Strokes[0], StrokeEnd.End);

        Assert.Equal((Start, Start), (_plan.CurrentPlanStroke!.Level, _fill.Level));
    }

    // CA-H089b1-6 (CA-58)
    [Fact]
    public void RaisingThreeTimesAndLoweringThree_ComesBack_AndEachChangeCanBeUndone()
    {
        _plan.PlacePoint(0, 0);

        Repeat(_fill.Raise, 3);
        Assert.Equal(Start + (3 * Step), _fill.Level);
        Repeat(_fill.Lower, 3);
        Assert.Equal(Start, _fill.Level);
        _plan.Undo();

        Assert.Equal((Start + Step, 1), (_fill.Level, _plan.CurrentStroke.Count));
    }

    // CA-H089b1-6: no limit; the evaluator says what cannot be done.
    [Fact]
    public void TheLevel_HasNoLimit()
    {
        _groundM = 0;
        _plan.PlacePoint(0, 0);

        Repeat(_fill.Lower, 100);

        Assert.Equal(-100 * Step, _fill.Level);
    }

    // CA-H089b1-8
    [Fact]
    public void WithATrenchPending_TheLevelKeysDoNothing()
    {
        _active = SubTool.Excavate;
        Draw(Square);
        var version = _plan.Version;

        _fill.Raise();
        _fill.Lower();

        Assert.Null(_fill.Level);
        Assert.Equal(version, _plan.Version);
    }

    // CA-H089b1-8
    [Fact]
    public void WithAFillPending_TheTrenchKeysDoNothing()
    {
        Draw(Square);
        var version = _plan.Version;

        _trench.Widen();
        _trench.Deepen();

        Assert.Equal((2_000, Metre, version), (_trench.WidthMm, _trench.Depth, _plan.Version));
    }

    // CA-H089b1-8
    [Fact]
    public void WithoutVertices_RaisingDoesNothing()
    {
        _fill.Raise();
        _fill.Lower();

        Assert.Equal((null, 0, false), (_fill.Level, _plan.Version, _plan.CanUndo));
    }

    // CA-H089b1-9
    [Theory]
    [InlineData(2.0, true)]
    [InlineData(1.999, false)]
    public void AnArea_IsKeptFromTheMinimumArea(double side, bool kept)
    {
        Draw((0, 0), (2, 0), (2, side), (0, side));
        Assert.Equal(kept, _plan.WouldKeep(_plan.CurrentPlanStroke!));

        _plan.FinishStroke();

        Assert.Equal(kept ? 1 : 0, _plan.Strokes.Count);
    }

    // CA-H089b1-9
    [Fact]
    public void AnAreaOfTwoVertices_IsDropped_AndUndoBringsItBack()
    {
        Draw((0, 0), (10, 0));
        Assert.False(_plan.WouldKeep(_plan.CurrentPlanStroke!));

        _plan.FinishStroke();
        Assert.False(_plan.HasContent);
        _plan.Undo();

        Assert.Equal(2, _plan.CurrentStroke.Count);
    }

    // CA-H089b1-9: the area is that of the even-odd rule, not the signed one.
    [Fact]
    public void ABowTie_IsKept()
    {
        Draw((0, 0), (20, 20), (20, 0), (0, 20));

        _plan.FinishStroke();

        Assert.Single(_plan.Strokes);
    }

    // CA-H089b1-9: a trench is still a line, whatever area it closes.
    [Fact]
    public void ATrenchOfTwoPoints_IsKept()
    {
        _active = SubTool.Excavate;
        Draw((0, 0), (10, 0));

        _plan.FinishStroke();

        Assert.Single(_plan.Strokes);
    }

    [Fact]
    public void TheWidthOfTheFirstSide_IsTheLeastOfAStroke() => Assert.Equal(2_000, _fill.MinWidthMm);

    private void DrawTrenchAndUndoIt()
    {
        _active = SubTool.Excavate;
        Draw((0, 0), (10, 0));
        _plan.Undo();
        _plan.Undo();
        _active = SubTool.Fill;
    }

    private void Draw(params (double X, double Z)[] points) =>
        Assert.All(points.ToArray(), point => Assert.Null(_plan.PlacePoint(point.X, point.Z)));

    private static void Repeat(Action change, int times)
    {
        for (var i = 0; i < times; i++)
        {
            change();
        }
    }
}
