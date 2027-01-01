using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015d: the width, depth, intake and slope of each stroke of a ditch.</summary>
public class DitchOptionsTests
{
    private const int HalfMetre = 5_000; // units of Elevation

    // The values of the base game (data/water/hydraulic_works/ditch_types.jsonc and data/game/tools/drawing.jsonc).
    private static readonly DitchLimits Earth = new(
        MinWidthM: 0.2,
        MaxWidthM: 1,
        DefaultWidthM: 0.5,
        MinDepthM: 0.2,
        MaxDepthM: 1,
        DefaultDepthM: 0.5,
        MinIntakeM: 0.05,
        MaxIntakeM: 1.5,
        DefaultSlope: new Ratio(0, 1));

    private static readonly DitchSteps Steps = new(
        WidthStepM: 0.1, DepthStepM: 0.1, IntakeStepM: 0.05, SlopeStepMPerM: 0.001, MaxSlopeMPerM: 0.05);

    private readonly ToolPlan _plan = new(minPointSpacingMm: 1_000);
    private readonly DitchOptions _ditch;

    public DitchOptionsTests() => _ditch = new DitchOptions(_plan, Earth, Steps);

    [Fact]
    public void Deepen_WithTheIntakeUntouched_TakesItAlong()
    {
        _ditch.Deepen();

        Assert.Equal((6_000, 6_000), (_ditch.Depth, _ditch.IntakeDepth));
    }

    [Fact]
    public void AtFirst_TheValuesAreThoseOfTheType() =>
        Assert.Equal(
            (500, HalfMetre, HalfMetre, new Ratio(0, 1)),
            (_ditch.WidthMm, _ditch.Depth, _ditch.IntakeDepth, _ditch.Slope));

    [Fact]
    public void EachButton_MovesItsValueOneStep()
    {
        _ditch.Widen();
        Assert.Equal(600, _ditch.WidthMm);
        _ditch.Narrow();
        _ditch.Narrow();
        Assert.Equal(400, _ditch.WidthMm);
        _ditch.Shallow();
        Assert.Equal(4_000, _ditch.Depth);
        _ditch.DeepenIntake();
        Assert.Equal(4_500, _ditch.IntakeDepth);
        _ditch.ShallowIntake();
        _ditch.ShallowIntake();
        Assert.Equal(3_500, _ditch.IntakeDepth);
        _ditch.Steepen();
        _ditch.Steepen();
        _ditch.Flatten();
        Assert.Equal(new Ratio(1, 1_000), _ditch.Slope);
    }

    [Theory]
    [InlineData(nameof(DitchOptions.Widen), 1_000, 5_000, 5_000, 0)]
    [InlineData(nameof(DitchOptions.Narrow), 200, 5_000, 5_000, 0)]
    [InlineData(nameof(DitchOptions.Deepen), 500, 10_000, 10_000, 0)]
    [InlineData(nameof(DitchOptions.Shallow), 500, 2_000, 2_000, 0)]
    [InlineData(nameof(DitchOptions.DeepenIntake), 500, 5_000, 15_000, 0)]
    [InlineData(nameof(DitchOptions.ShallowIntake), 500, 5_000, 500, 0)]
    [InlineData(nameof(DitchOptions.Steepen), 500, 5_000, 5_000, 50)]
    [InlineData(nameof(DitchOptions.Flatten), 500, 5_000, 5_000, 0)]
    public void AButtonHeld_StopsAtItsLimit_AndThereItIsNoStep(
        string button, int widthMm, int depth, int intake, int slopeThousandths)
    {
        _plan.PlacePoint(0, 0);
        var press = Button(button);
        for (var i = 0; i < 250; i++)
        {
            press();
        }

        var version = _plan.Version;
        press();

        var expected = (widthMm, depth, intake, new Ratio(slopeThousandths, 1_000));
        Assert.Equal(expected, (_ditch.WidthMm, _ditch.Depth, _ditch.IntakeDepth, _ditch.Slope));
        Assert.Equal(version, _plan.Version);
    }

    // CE-15
    [Theory]
    [InlineData(0.001, 4_000)]
    [InlineData(0.0001, 3_100)]
    public void Steepen_FromTheSlopeOfTheType_AddsTheStepOfData(double step, int millionths)
    {
        var ditch = new DitchOptions(
            new ToolPlan(1_000),
            Earth with { DefaultSlope = new Ratio(3, 1_000) },
            Steps with { SlopeStepMPerM = step });

        ditch.Steepen();

        Assert.Equal(new Ratio(millionths, 1_000_000), ditch.Slope);
    }

    [Fact]
    public void ATouchedIntake_StaysWhenTheDepthChanges_UntilItIsMadeEqualAgain()
    {
        _ditch.ShallowIntake();
        _ditch.Deepen();
        Assert.Equal((6_000, 4_500), (_ditch.Depth, _ditch.IntakeDepth));

        _ditch.DeepenIntake();
        _ditch.DeepenIntake();
        _ditch.DeepenIntake();
        _ditch.Deepen();

        Assert.Equal((7_000, 7_000), (_ditch.Depth, _ditch.IntakeDepth));
    }

    [Fact]
    public void TheValues_AreRememberedFromOneStrokeToTheNext()
    {
        Draw(0, 10);
        _ditch.Widen();
        _ditch.ShallowIntake();
        _ditch.Steepen();
        _plan.FinishStroke();

        Draw(20, 30);

        Assert.Equal(new StrokeSize(600, HalfMetre), _plan.CurrentPlanStroke!.Size);
        Assert.Equal(new StrokeBed(4_500, new Ratio(1, 1_000)), _plan.CurrentPlanStroke.Bed);
    }

    [Fact]
    public void ANewDepthWithOnePoint_SizesTheWholeStroke_AndKeepsTheTouchedIntake()
    {
        _ditch.ShallowIntake();
        Draw(0);

        _ditch.Deepen();
        _plan.PlacePoint(10, 0);

        Assert.Empty(_plan.Strokes);
        Assert.Equal(new StrokeSize(500, 6_000), _plan.CurrentPlanStroke!.Size);
        Assert.Equal(4_500, _plan.CurrentPlanStroke.Bed!.Value.IntakeDepth);
    }

    // Story 015f. With both points in one cell there is no face yet.
    [Fact]
    public void ANewSizeWithNoFaceYet_SizesTheWholeStroke_AndUndoGivesTheSizeBack()
    {
        _ditch.ShallowIntake();
        DrawInsideACell();
        _ditch.Deepen();

        _plan.PlacePoint(10, 0);

        AssertSized();
        _plan.Undo();
        Assert.Equal((new StrokeSize(500, HalfMetre), 2), (_plan.CurrentPlanStroke!.Size, _plan.CurrentStroke.Count));
        _plan.Redo();
        AssertSized();
        Assert.True(_plan.TryStepBack());
        Assert.Equal(new StrokeSize(500, HalfMetre), _plan.CurrentPlanStroke!.Size);

        void AssertSized()
        {
            Assert.Empty(_plan.Strokes);
            Assert.Equal((new StrokeSize(500, 6_000), 3), (_plan.CurrentPlanStroke!.Size, _plan.CurrentStroke.Count));
            Assert.Equal(4_500, _plan.CurrentPlanStroke.Bed!.Value.IntakeDepth);
        }
    }

    [Fact]
    public void ANewSizeWithNoFaceYet_WithACurveOfTwoArcs_IsStillOneStrokeAndOneStep()
    {
        _ditch.ShallowIntake();
        DrawInsideACell();
        _ditch.Deepen();

        Assert.Null(_plan.Click(ClickShape.TwoArcs, 30));

        Assert.Empty(_plan.Strokes);
        Assert.Equal((new StrokeSize(500, 6_000), 4), (_plan.CurrentPlanStroke!.Size, _plan.CurrentStroke.Count));
        Assert.Equal(4_500, _plan.CurrentPlanStroke.Bed!.Value.IntakeDepth);
        _plan.Undo();
        Assert.Equal((new StrokeSize(500, HalfMetre), 2), (_plan.CurrentPlanStroke!.Size, _plan.CurrentStroke.Count));
    }

    [Theory]
    [InlineData(nameof(DitchOptions.Widen), 600, 5_000)]
    [InlineData(nameof(DitchOptions.Shallow), 500, 4_000)]
    public void ANewSizeWithAPart_CutsThere_AndTheNewDitchTakesItsDepthAsIntake(string button, int widthMm, int depth)
    {
        _ditch.ShallowIntake();
        Draw(0, 10);
        Button(button)();

        _plan.PlacePoint(20, 0);

        var ended = Assert.Single(_plan.Strokes);
        Assert.Equal(new StrokeSize(500, HalfMetre), ended.Size);
        Assert.Equal(4_500, ended.Bed!.Value.IntakeDepth);
        Assert.Equal(new StrokeSize(widthMm, depth), _plan.CurrentPlanStroke!.Size);
        Assert.Equal(ended.Points[^1], _plan.CurrentPlanStroke.Points[0]);
        Assert.Null(_plan.CurrentPlanStroke.Bed!.Value.IntakeDepth);
        Assert.Equal(depth, _ditch.IntakeDepth);

        _plan.Undo();

        Assert.Empty(_plan.Strokes);
        Assert.Equal(4_500, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);
        _plan.Redo();
        Assert.Equal(depth, _ditch.IntakeDepth);
        Assert.Equal(4_500, Assert.Single(_plan.Strokes).Bed!.Value.IntakeDepth);
    }

    // Every way a click can cut: whatever it draws, and whether the stroke was being drawn or was opened again.
    [Theory]
    [MemberData(nameof(ClicksThatCut))]
    public void AnyClickThatCuts_StartsADitchWithItsDepthAsIntake(ClickShape shape, StrokeEnd? reopened)
    {
        _ditch.ShallowIntake();
        Draw(0, 10);
        if (reopened is { } end)
        {
            _plan.FinishStroke();
            _plan.Reopen(_plan.Strokes[0], end);
        }

        _ditch.Deepen();
        Assert.Null(_plan.Click(shape, 30));

        AssertCut();
        _plan.Undo();
        Assert.Empty(_plan.Strokes);
        Assert.Equal((4_500, 2), (_plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth, _plan.CurrentStroke.Count));
        _plan.Redo();
        AssertCut();
        Assert.True(_plan.TryStepBack());
        Assert.Equal(4_500, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);

        void AssertCut()
        {
            Assert.Equal(4_500, Assert.Single(_plan.Strokes).Bed!.Value.IntakeDepth);
            Assert.Equal(new StrokeSize(500, 6_000), _plan.CurrentPlanStroke!.Size);
            Assert.Null(_plan.CurrentPlanStroke.Bed!.Value.IntakeDepth);
            Assert.Equal(6_000, _ditch.IntakeDepth);
        }
    }

    public static TheoryData<ClickShape, StrokeEnd?> ClicksThatCut()
    {
        var clicks = new TheoryData<ClickShape, StrokeEnd?>();
        foreach (var shape in Enum.GetValues<ClickShape>())
        {
            clicks.Add(shape, null);
            clicks.Add(shape, StrokeEnd.Start);
            clicks.Add(shape, StrokeEnd.End);
        }

        return clicks;
    }

    [Fact]
    public void ANewIntakeOrSlope_GoesForTheWholeStrokeInProgress_WithoutCuttingIt()
    {
        Draw(0, 10);

        _ditch.DeepenIntake();
        _ditch.Steepen();
        _plan.PlacePoint(20, 0);

        Assert.Empty(_plan.Strokes);
        Assert.Equal(new StrokeBed(5_500, new Ratio(1, 1_000)), _plan.CurrentPlanStroke!.Bed);
    }

    [Fact]
    public void AFinishedStroke_NeverChanges_AlsoAfterUndoingAndRedoing()
    {
        var drawn = new StrokeBed(4_500, new Ratio(1, 1_000));
        _ditch.ShallowIntake();
        _ditch.Steepen();
        Draw(0, 10);
        _plan.FinishStroke();

        _ditch.ShallowIntake();
        _ditch.Steepen();

        Assert.Equal(drawn, Assert.Single(_plan.Strokes).Bed);
        while (_plan.CanUndo)
        {
            _plan.Undo();
        }

        _ditch.DeepenIntake();
        while (_plan.CanRedo)
        {
            _plan.Redo();
        }

        Assert.Equal(drawn, Assert.Single(_plan.Strokes).Bed);
    }

    // Rule 9 of the base: what is chosen with an empty plan is for the next stroke, not for the one that comes back.
    [Fact]
    public void AStrokeUndoneToNothingAndRedone_HasItsIntakeAndSlopeAgain()
    {
        _ditch.Steepen();
        Draw(0, 10);
        _plan.Undo();
        _plan.Undo();

        _ditch.Steepen();
        _ditch.ShallowIntake();
        _plan.Redo();
        _plan.Redo();

        Assert.Equal(new StrokeBed(null, new Ratio(1, 1_000)), _plan.CurrentPlanStroke!.Bed);
    }

    // The intake chosen after a cut is of the ditch the cut started: it leaves and comes back with it.
    [Fact]
    public void SteppingBackOverACut_GivesEachDitchItsOwnIntake()
    {
        _ditch.ShallowIntake();
        Draw(0, 10);
        _ditch.Widen();
        _plan.PlacePoint(20, 0);
        _ditch.DeepenIntake();
        Assert.Equal(5_500, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);

        Assert.True(_plan.TryStepBack());
        Assert.Equal(4_500, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);
        _plan.Undo();
        Assert.Equal(4_500, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);
        _plan.Redo();
        _plan.Redo();

        Assert.Equal(4_500, Assert.Single(_plan.Strokes).Bed!.Value.IntakeDepth);
        Assert.Equal(5_500, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);
    }

    [Theory]
    [InlineData(StrokeEnd.Start)]
    [InlineData(StrokeEnd.End)]
    public void AReopenedStroke_HasItsIntakeAndSlopeInForce_UntilItIsUndone(StrokeEnd end)
    {
        var drawn = new StrokeBed(4_500, new Ratio(1, 1_000));
        var chosen = new StrokeBed(4_000, new Ratio(2, 1_000));
        _ditch.ShallowIntake();
        _ditch.Steepen();
        Draw(0, 10);
        _plan.FinishStroke();
        _ditch.ShallowIntake();
        _ditch.Steepen();

        _plan.Reopen(_plan.Strokes[0], end);

        Assert.Equal(drawn, _plan.CurrentPlanStroke!.Bed);
        Assert.Equal(drawn, new StrokeBed(_ditch.IntakeDepth, _ditch.Slope));
        _plan.FinishStroke();
        Assert.Equal(drawn, Assert.Single(_plan.Strokes).Bed);
        _plan.Undo();
        _plan.Undo();
        Assert.Equal(chosen, new StrokeBed(_ditch.IntakeDepth, _ditch.Slope));
        Assert.Equal(drawn, Assert.Single(_plan.Strokes).Bed);
    }

    [Fact]
    public void WithANewDepthWaitingForItsClick_TheIntakeMovesFromTheDepthOfTheStroke()
    {
        Draw(0, 10);
        _ditch.Shallow();

        _ditch.ShallowIntake();
        Assert.Equal((4_500, 4_500), (_ditch.IntakeDepth, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth));

        _ditch.DeepenIntake();
        Assert.Equal((HalfMetre, null), (_ditch.IntakeDepth, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth));

        _ditch.DeepenIntake();
        Assert.Equal((5_500, 5_500), (_ditch.IntakeDepth, _plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth));
    }

    [Fact]
    public void ADiscardedPlan_LeavesTheIntakeAndSlopeInForce()
    {
        Draw(0, 10);
        _ditch.ShallowIntake();
        _ditch.Steepen();

        _plan.TryDiscard(confirmed: true);

        Assert.Equal((4_500, new Ratio(1, 1_000)), (_ditch.IntakeDepth, _ditch.Slope));
    }

    // A plan that came back holds the content alone once the point that started it is taken from under it.
    [Fact]
    public void WithOnlyAPlanThatCameBack_TheIntakeStillStaysAndMoves()
    {
        Draw(0);
        _ditch.ShallowIntake();
        _plan.Return([new([new(50_000, 0), new(60_000, 0)]) { SubTool = SubTool.Ditch }]);

        _plan.TryStepBack();
        Assert.Equal(4_500, _ditch.IntakeDepth);
        _ditch.ShallowIntake();
        Assert.Equal(4_000, _ditch.IntakeDepth);
        _plan.TryDiscard(confirmed: true);

        Assert.Equal(4_000, _ditch.IntakeDepth);
    }

    [Fact]
    public void WithAPlanOfAnotherSubTool_TheButtonsDoNothing()
    {
        var subTool = SubTool.Excavate;
        _plan.Register(new StrokeRule(SubTool.Excavate));
        _plan.FollowSubTool(() => subTool);
        _plan.PlacePoint(0, 0);
        var version = _plan.Version;

        _ditch.Deepen();
        _ditch.Widen();
        _ditch.DeepenIntake();
        _ditch.Steepen();

        Assert.Equal((500, HalfMetre, HalfMetre), (_ditch.WidthMm, _ditch.Depth, _ditch.IntakeDepth));
        Assert.Equal(version, _plan.Version);
    }

    private void Draw(params int[] xMetres)
    {
        foreach (var x in xMetres)
        {
            _plan.PlacePoint(x, 0);
        }
    }

    // Cells are two metres wide.
    private void DrawInsideACell()
    {
        _plan.PlacePoint(0.2, 1);
        _plan.PlacePoint(1.8, 1);
    }

    private Action Button(string name) =>
        typeof(DitchOptions).GetMethod(name)!.CreateDelegate<Action>(_ditch);
}
