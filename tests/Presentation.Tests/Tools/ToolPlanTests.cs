using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

public class ToolPlanTests
{
    private const int MinSpacingMm = 2000;

    private readonly ToolPlan _plan = new(MinSpacingMm);

    [Fact]
    public void PlacingAPoint_WithoutAPlan_StartsDrawing()
    {
        Assert.Equal(PlanState.Empty, _plan.State);

        Assert.Null(_plan.PlacePoint(1, 1));

        Assert.Equal(PlanState.Drawing, _plan.State);
        Assert.True(_plan.HasContent);
    }

    [Fact]
    public void FinishingAStrokeOfTwoPoints_MakesAPlan()
    {
        Draw(0, 10);

        Assert.Equal(PlanState.Planned, _plan.State);
        Assert.Equal([new Mm2(0, 0), new Mm2(10_000, 0)], Assert.Single(_plan.Strokes).Points);
        Assert.Empty(_plan.CurrentStroke);
    }

    [Fact]
    public void FinishingAStrokeOfOnePoint_DiscardsIt()
    {
        _plan.PlacePoint(0, 0);

        _plan.FinishStroke();

        Assert.Equal(PlanState.Empty, _plan.State);
        Assert.Empty(_plan.Strokes);
    }

    [Fact]
    public void FinishingAStrokeOfOnePoint_KeepsTheOtherStrokes()
    {
        Draw(0, 10);
        _plan.PlacePoint(30, 0);

        _plan.FinishStroke();

        Assert.Equal(PlanState.Planned, _plan.State);
        Assert.Single(_plan.Strokes);
    }

    [Theory]
    [InlineData(1.2345, -0.0005, 1235, -1)]
    [InlineData(1.2344, 0.0004, 1234, 0)]
    public void APoint_IsKeptInWholeMillimetres(double x, double z, int xMm, int zMm)
    {
        _plan.PlacePoint(x, z);

        Assert.Equal(new Mm2(xMm, zMm), Assert.Single(_plan.CurrentStroke));
    }

    [Fact]
    public void APointTooCloseToTheLastOne_IsNotPlacedAndSaysWhy()
    {
        _plan.PlacePoint(0, 0);
        var version = _plan.Version;

        Assert.Equal("node_spacing", _plan.PlacePoint(1.999, 0));

        Assert.Single(_plan.CurrentStroke);
        Assert.Equal(version, _plan.Version);
    }

    [Fact]
    public void APointExactlyAtTheSpacing_IsPlaced()
    {
        _plan.PlacePoint(0, 0);

        Assert.Null(_plan.PlacePoint(2, 0));
    }

    [Fact]
    public void UndoAndRedo_WalkThePointsAndTheEndOfTheStroke()
    {
        Draw(0, 10);

        _plan.Undo();
        Assert.Equal(PlanState.Drawing, _plan.State);
        Assert.Equal(2, _plan.CurrentStroke.Count);
        _plan.Undo();
        _plan.Undo();
        Assert.Equal(PlanState.Empty, _plan.State);

        _plan.Redo();
        _plan.Redo();
        _plan.Redo();
        Assert.Equal(PlanState.Planned, _plan.State);
        Assert.Equal(2, Assert.Single(_plan.Strokes).Points.Count);
    }

    [Fact]
    public void ANewStep_ForgetsWhatCouldBeRedone()
    {
        _plan.PlacePoint(0, 0);
        _plan.Undo();

        _plan.PlacePoint(5, 0);
        _plan.Redo();

        Assert.False(_plan.CanRedo);
        Assert.Equal([new Mm2(5000, 0)], _plan.CurrentStroke);
    }

    [Fact]
    public void Undo_WithAnEmptyPlan_DoesNothing()
    {
        _plan.Undo();

        Assert.False(_plan.CanUndo);
        Assert.Equal(0, _plan.Version);
    }

    [Fact]
    public void Escape_UndoesTheLastPointAndItCanBeRedone()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);

        Assert.True(_plan.TryStepBack(undoesPoints: true));
        Assert.Single(_plan.CurrentStroke);
        _plan.Redo();

        Assert.Equal(2, _plan.CurrentStroke.Count);
    }

    [Fact]
    public void TheRightClick_UndoesNoPoint()
    {
        _plan.PlacePoint(0, 0);

        Assert.False(_plan.TryStepBack(undoesPoints: false));

        Assert.Single(_plan.CurrentStroke);
    }

    [Fact]
    public void Escape_WithoutPointsInTheStroke_HasNothingToStepBackFrom()
    {
        Draw(0, 10);

        Assert.False(_plan.TryStepBack(undoesPoints: true));
        Assert.Equal(PlanState.Planned, _plan.State);
    }

    [Fact]
    public void Discarding_WithContent_AsksForConfirmationFirst()
    {
        Draw(0, 10);

        Assert.False(_plan.TryDiscard(confirmed: false));
        Assert.Equal(PlanState.Planned, _plan.State);

        Assert.True(_plan.TryDiscard(confirmed: true));
        Assert.Equal(PlanState.Empty, _plan.State);
        Assert.False(_plan.CanUndo);
        Assert.False(_plan.CanRedo);
    }

    [Fact]
    public void Discarding_WithoutContent_NeedsNoConfirmation()
    {
        Assert.True(_plan.TryDiscard(confirmed: false));
        Assert.Equal(0, _plan.Version);
    }

    [Fact]
    public void APlanThatComesBack_WithoutAPlan_BecomesThePlan()
    {
        _plan.Return([Stroke(0, 10)]);

        Assert.Equal(PlanState.Planned, _plan.State);
        Assert.Single(_plan.Strokes);
    }

    [Fact]
    public void APlanThatComesBack_IsOneStepAndLeavesTheStrokeInProgress()
    {
        Draw(0, 10);
        _plan.PlacePoint(30, 0);

        _plan.Return([Stroke(50, 60), Stroke(70, 80)]);

        Assert.Equal(3, _plan.Strokes.Count);
        Assert.Single(_plan.CurrentStroke);
        _plan.Undo();
        Assert.Single(_plan.Strokes);
        Assert.Single(_plan.CurrentStroke);
        _plan.Redo();
        Assert.Equal(3, _plan.Strokes.Count);
    }

    [Fact]
    public void Escape_AfterAPlanCameBack_StillUndoesThePoint()
    {
        _plan.PlacePoint(0, 0);
        _plan.Return([Stroke(50, 60)]);

        Assert.True(_plan.TryStepBack(undoesPoints: true));

        Assert.Empty(_plan.CurrentStroke);
        Assert.Single(_plan.Strokes);
        _plan.Redo();
        Assert.Single(_plan.CurrentStroke);
    }

    [Fact]
    public void EveryChange_RaisesTheVersionAndAskingDoesNot()
    {
        var last = _plan.Version;
        void Raised()
        {
            Assert.True(_plan.Version > last);
            last = _plan.Version;
        }

        _plan.PlacePoint(0, 0);
        Raised();
        _plan.PlacePoint(10, 0);
        Raised();
        _plan.FinishStroke();
        Raised();
        _plan.Undo();
        Raised();
        _plan.Redo();
        Raised();
        _plan.Return([Stroke(50, 60)]);
        Raised();
        _plan.TryDiscard(confirmed: true);
        Raised();

        _ = (_plan.State, _plan.HasContent, _plan.Strokes.Sum(s => s.Points.Count), _plan.CurrentStroke, _plan.CanUndo);
        _plan.FinishStroke();
        _plan.ReleaseSelectionAndGesture();
        Assert.Equal(last, _plan.Version);
    }

    [Fact]
    public void AnAdjustment_IsAStepInOrderWithThePoints()
    {
        var depth = 1;
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);

        _plan.Adjust(() => depth = 2, () => depth = 1);
        _plan.Undo();
        _plan.PlacePoint(20, 0);
        _plan.Undo();
        _plan.Undo();
        Assert.Equal(1, depth);
        Assert.Equal(2, _plan.CurrentStroke.Count);

        _plan.Redo();
        Assert.Equal(2, depth);
        Assert.Equal(2, _plan.CurrentStroke.Count);
    }

    [Fact]
    public void TwoPointsAnAdjustmentAndAPoint_UndoneTwice_LeaveTwoPointsAndTheAdjustmentReverted()
    {
        var depth = 1;
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);
        _plan.Adjust(() => depth = 2, () => depth = 1);
        _plan.PlacePoint(20, 0);
        Assert.Equal(2, depth);

        _plan.Undo();
        _plan.Undo();

        Assert.Equal(2, _plan.CurrentStroke.Count);
        Assert.Equal(1, depth);
    }

    [Fact]
    public void AnAdjustment_WithAnEmptyPlan_IsAppliedWithoutAStep()
    {
        var depth = 1;

        _plan.Adjust(() => depth = 2, () => depth = 1);
        _plan.Undo();

        Assert.Equal(2, depth);
        Assert.False(_plan.CanUndo);
    }

    [Fact]
    public void AnAdjustment_ForgetsWhatCouldBeRedone()
    {
        var depth = 1;
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);
        _plan.Undo();
        Assert.True(_plan.CanRedo);

        _plan.Adjust(() => depth = 2, () => depth = 1);

        Assert.False(_plan.CanRedo);
        Assert.Equal(2, depth);
    }

    [Fact]
    public void DiscardingThePlan_DoesNotRevertTheAdjustments()
    {
        var depth = 1;
        _plan.PlacePoint(0, 0);
        _plan.Adjust(() => depth = 2, () => depth = 1);

        _plan.TryDiscard(confirmed: true);

        Assert.Equal(2, depth);
        Assert.False(_plan.CanUndo);
    }

    [Fact]
    public void EveryAdjustmentAndItsUndoAndRedo_RaiseTheVersion()
    {
        _plan.PlacePoint(0, 0);
        var last = _plan.Version;

        _plan.Adjust(() => { }, () => { });
        Assert.True(_plan.Version > last);
        last = _plan.Version;
        _plan.Undo();
        Assert.True(_plan.Version > last);
        last = _plan.Version;
        _plan.Redo();
        Assert.True(_plan.Version > last);
    }

    [Fact]
    public void AnAdjustmentWithAnEmptyPlan_RaisesTheVersion()
    {
        var last = _plan.Version;

        _plan.Adjust(() => { }, () => { });

        Assert.True(_plan.Version > last);
    }

    private static PlanStroke Stroke(int fromM, int toM) =>
        new([new Mm2(fromM * 1000, 0), new Mm2(toM * 1000, 0)]);

    private void Draw(double fromM, double toM)
    {
        _plan.PlacePoint(fromM, 0);
        _plan.PlacePoint(toM, 0);
        _plan.FinishStroke();
    }
}
