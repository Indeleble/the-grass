using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 100: a new width or depth applies to what is drawn from then on.</summary>
public partial class ToolPlanTests
{
    private static readonly StrokeSize Narrow = new(2_000, 10_000);
    private static readonly StrokeSize Wide = new(4_000, 10_000);
    private static readonly StrokeSize Deep = new(2_000, 20_000);

    private static readonly Mm2 P1 = new(0, 0);
    private static readonly Mm2 P2 = new(10_000, 0);
    private static readonly Mm2 P3 = new(20_000, 0);

    private StrokeSize _size = Narrow;

    // CA-H100-1
    [Theory]
    [InlineData(4_000, 10_000)]
    [InlineData(2_000, 20_000)]
    public void APointAfterANewSize_EndsTheStrokeAndStartsAnotherThere(int widthMm, int depth)
    {
        var next = new StrokeSize(widthMm, depth);
        PlaceSized(0, 10);

        Choose(next);

        Assert.Empty(_plan.Strokes);
        AssertCurrent(Narrow, P1, P2);

        _plan.PlacePoint(20, 0);

        AssertStroke(Assert.Single(_plan.Strokes), Narrow, P1, P2);
        AssertCurrent(next, P2, P3);
    }

    // CA-H100-2
    [Fact]
    public void APointWithTheSameSize_GoesOnTheStroke()
    {
        PlaceSized(0, 10, 20);

        Assert.Empty(_plan.Strokes);
        AssertCurrent(Narrow, P1, P2, P3);
    }

    // CA-H100-2
    [Fact]
    public void ANewSizeTakenBackBeforeThePoint_DoesNotCut_AndKeepsBothSteps()
    {
        PlaceSized(0, 10);
        Choose(Wide);
        Choose(Narrow);

        _plan.PlacePoint(20, 0);

        Assert.Empty(_plan.Strokes);
        AssertCurrent(Narrow, P1, P2, P3);
        _plan.Undo();
        _plan.Undo();
        Assert.Equal(Wide, _size);
        _plan.Undo();
        Assert.Equal(Narrow, _size);
    }

    // CA-H100-3
    [Fact]
    public void ANewSizeWithOnePoint_SizesTheStrokeWithTheNewOne()
    {
        PlaceSized(0);
        Assert.Null(_plan.CurrentPlanStroke!.Size);

        Choose(Wide);
        _plan.PlacePoint(10, 0);

        Assert.Empty(_plan.Strokes);
        AssertCurrent(Wide, P1, P2);
    }

    // CA-H100-3
    [Fact]
    public void ChangingTheSizeAndFinishing_NeverLeavesAStrokeOfOnePoint()
    {
        PlaceSized(0);
        Choose(Wide);
        Choose(Narrow);
        _plan.FinishStroke();
        Assert.Empty(_plan.Strokes);

        PlaceSized(0, 10);
        Choose(Wide);
        Choose(Deep);
        _plan.FinishStroke();

        AssertStroke(Assert.Single(_plan.Strokes), Narrow, P1, P2);
        Assert.Empty(_plan.CurrentStroke);
    }

    // CA-H100-4
    [Theory]
    [InlineData(4_000, 10_000)]
    [InlineData(2_000, 20_000)]
    public void AFinishedStroke_KeepsItsSize(int widthMm, int depth)
    {
        PlaceSized(0, 10);
        Choose(new StrokeSize(widthMm, depth));

        _plan.FinishStroke();
        Choose(Wide);
        Choose(Deep);

        AssertStroke(Assert.Single(_plan.Strokes), Narrow, P1, P2);
    }

    // CA-H100-5
    [Fact]
    public void UndoAndRedo_WalkTheCutAsOneStep()
    {
        CutAtTheSecondPoint();

        _plan.Undo();
        AssertBeforeTheCut(Wide);
        _plan.Undo();
        Assert.Equal(Narrow, _size);
        _plan.Redo();
        _plan.Redo();

        AssertCut();
        Assert.False(_plan.CanRedo);
    }

    // CA-H100-5
    [Fact]
    public void ANewStepAfterUndoingTheCut_ForgetsIt()
    {
        CutAtTheSecondPoint();
        _plan.Undo();

        Choose(Deep);

        Assert.False(_plan.CanRedo);
        AssertBeforeTheCut(Deep);
    }

    // CA-H100-6
    [Fact]
    public void Escape_UndoesTheWholeCut_AndThenThePoint()
    {
        CutAtTheSecondPoint();

        Assert.True(_plan.TryStepBack());
        AssertBeforeTheCut(Wide);
        Assert.True(_plan.TryStepBack());

        AssertCurrent(null, P1);
        Assert.Empty(_plan.Strokes);
        Assert.Equal(Wide, _size);
    }

    // CA-H100-6
    [Fact]
    public void Escape_AfterAPlanCameBack_UndoesTheCutAndLeavesWhatCameBack()
    {
        CutAtTheSecondPoint();
        var returned = Stroke(50, 60);
        _plan.Return([returned]);

        Assert.True(_plan.TryStepBack());

        Assert.Same(returned, Assert.Single(_plan.Strokes));
        AssertCurrent(Narrow, P1, P2);
    }

    // CA-H100-6: after the cut, the points of the new stroke go one by one and the cut goes last.
    [Fact]
    public void Escape_WithAPointAfterTheCut_UndoesThatPointFirst()
    {
        CutAtTheSecondPoint();
        _plan.PlacePoint(30, 0);

        _plan.TryStepBack();
        AssertCut();
        _plan.TryStepBack();

        AssertBeforeTheCut(Wide);
    }

    // CA-H100-7
    [Fact]
    public void UndoingTheEndOfAStroke_BringsItBackWithItsSize_AndTheNextPointCuts()
    {
        PlaceSized(0, 10);
        Choose(Wide);
        _plan.FinishStroke();

        _plan.Undo();
        AssertBeforeTheCut(Wide);
        _plan.Redo();
        AssertStroke(Assert.Single(_plan.Strokes), Narrow, P1, P2);
        _plan.Undo();
        _plan.PlacePoint(20, 0);

        AssertCut();
    }

    // CA-H100-8
    [Fact]
    public void AStrokeReversedOrReturned_KeepsItsSize()
    {
        var stroke = new PlanStroke([P1, P2]) { Size = Wide };

        Assert.Equal(Wide, stroke.Reversed().Size);
        _plan.Return([stroke]);
        Assert.Equal(Wide, Assert.Single(_plan.Strokes).Size);
    }

    // CA-H100-8: a stroke opened again carries its size, and the next point cuts when another is chosen.
    [Fact]
    public void AReopenedStroke_KeepsItsSizeUntilAPointCutsIt()
    {
        PlaceSized(0, 10);
        _plan.FinishStroke();

        _plan.Reopen(_plan.Strokes[0], StrokeEnd.End);
        AssertCurrent(Narrow, P1, P2);
        Choose(Wide);
        _plan.PlacePoint(20, 0);

        AssertCut();
    }

    // CA-H100-9
    [Fact]
    public void APlanWithoutSizes_NeverCuts()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);
        _plan.Adjust(() => { }, () => { });

        _plan.PlacePoint(20, 0);
        Assert.Empty(_plan.Strokes);
        _plan.FinishStroke();

        var stroke = Assert.Single(_plan.Strokes);
        Assert.Equal([P1, P2, P3], stroke.Points);
        Assert.Null(stroke.Size);
    }

    // CA-H100-11 a: the step redoes with the size it was made with, not with the one chosen now.
    [Fact]
    public void RedoingAfterTwoEscapes_GivesTheCutAsItWas()
    {
        CutAtTheSecondPoint();
        _plan.TryStepBack();
        _plan.TryStepBack();

        _plan.Redo();
        AssertBeforeTheCut(Wide);
        _plan.Redo();

        AssertCut();
    }

    // CA-H100-11 b
    [Fact]
    public void ANewPointAfterTwoEscapes_SizesTheStrokeWithTheSizeChosenNow()
    {
        CutAtTheSecondPoint();
        _plan.TryStepBack();
        _plan.TryStepBack();

        _plan.PlacePoint(10, 0);

        Assert.Empty(_plan.Strokes);
        AssertCurrent(Wide, P1, P2);
        Assert.False(_plan.CanRedo);
    }

    // CA-H100-1 and CA-H100-5: the point shared by both strokes stays anchored.
    [Fact]
    public void ACut_KeepsTheAnchorOfTheJoint_OnBothStrokesAndAfterUndoingIt()
    {
        var joint = new Anchor(AnchorKind.Node, 7);
        PlaceSized(0);
        _plan.PlacePoint(10, 0, joint);
        Choose(Wide);

        _plan.PlacePoint(20, 0);

        Assert.Equal(joint, Assert.Single(_plan.Strokes).Anchors[^1]);
        Assert.Equal(joint, _plan.CurrentPlanStroke!.Anchors[0]);
        _plan.Undo();
        Assert.Equal(joint, _plan.CurrentPlanStroke!.Anchors[^1]);
    }

    private void PlaceSized(params int[] xMetres)
    {
        _plan.Register(new StrokeRule(SubTool.Excavate) { Size = () => _size });
        foreach (var x in xMetres)
        {
            _plan.PlacePoint(x, 0);
        }
    }

    // As the options of a tool do it: a step of the plan.
    private void Choose(StrokeSize next)
    {
        var previous = _size;
        _plan.Adjust(() => _size = next, () => _size = previous);
    }

    private void CutAtTheSecondPoint()
    {
        PlaceSized(0, 10);
        Choose(Wide);
        _plan.PlacePoint(20, 0);
    }

    private void AssertCut()
    {
        AssertStroke(Assert.Single(_plan.Strokes), Narrow, P1, P2);
        AssertCurrent(Wide, P2, P3);
    }

    private void AssertBeforeTheCut(StrokeSize chosen)
    {
        Assert.Empty(_plan.Strokes);
        AssertCurrent(Narrow, P1, P2);
        Assert.Equal(chosen, _size);
    }

    private void AssertCurrent(StrokeSize? size, params Mm2[] points)
    {
        var current = _plan.CurrentPlanStroke!;
        Assert.Equal(points, current.Points.ToArray());
        Assert.Equal(size, current.Size);
    }

    private static void AssertStroke(PlanStroke stroke, StrokeSize size, params Mm2[] points)
    {
        Assert.Equal(points, stroke.Points.ToArray());
        Assert.Equal(size, stroke.Size);
    }
}
