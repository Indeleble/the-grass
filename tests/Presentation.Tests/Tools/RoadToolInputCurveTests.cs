using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 051: the curve mode in plan, tangent and by three points.</summary>
public class RoadToolInputCurveTests
{
    private const int SpacingMm = 2000;
    private const int MinRadiusMm = 3000;
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly CurveLimits Limits = new(MinRadiusMm, ToleranceMm: 1);

    private readonly ToolPlan _roads = new(SpacingMm);
    private readonly ToolPlan _terrain = new(SpacingMm);
    private readonly ToolSelector _selector;
    private Vector3? _ground = default(Vector3);
    private RoadToolInput _input;

    public RoadToolInputCurveTests()
    {
        _selector = new ToolSelector(_roads, _terrain, RoadToolInputTests.Profiles());
        _input = InputWith(Limits);
        _selector.Select(ToolKind.Roads);
    }

    private ToolOptions Options => _selector.Options(ToolKind.Roads);

    // CA-H051-1
    [Fact]
    public void TheModeStartsStraightWithTheTangentCurve()
    {
        Assert.Equal((PlanShape.Straight, CurveGesture.Tangent), (Options.Shape, Options.Gesture));
    }

    // CA-H051-1: the curve alternates with the straight line only; the free mode is skipped.
    [Fact]
    public void TogglingTheCurveAlternatesStraightAndCurve()
    {
        Assert.True(_input.ToggleCurve());
        var first = Options.Shape;
        Assert.True(_input.ToggleCurve());

        Assert.Equal((PlanShape.Curve, PlanShape.Straight), (first, Options.Shape));
    }

    // CA-H051-1
    [Fact]
    public void TheThreePointsOptionIsOnlyForTheCurveAndIsRemembered()
    {
        Assert.False(_input.ToggleThreePoints());
        _input.ToggleCurve();
        Assert.True(_input.ToggleThreePoints());
        _input.ToggleCurve();
        _selector.Select(ToolKind.Terrain);
        _selector.Select(ToolKind.Roads);
        _input.ToggleCurve();

        Assert.Equal((PlanShape.Curve, CurveGesture.ThreePoints), (Options.Shape, Options.Gesture));
    }

    // CA-H051-1: a change of option with points in the plan is a step (rule 6).
    [Fact]
    public void TogglingWithAPlanIsAStepOfUndo()
    {
        ClickAt(0, 0);
        _input.ToggleCurve();

        _roads.Undo();

        Assert.Equal(PlanShape.Straight, Options.Shape);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H051-6
    [Fact]
    public void WithoutLimitsTheCurveIsNotOffered()
    {
        _input = InputWith(null);

        Assert.False(_input.ToggleCurve());
        Assert.Equal(PlanShape.Straight, Options.Shape);
    }

    // CA-H051-2: from the last point, along the way the previous part was going.
    [Fact]
    public void TheTangentCurveContinuesThePreviousPart()
    {
        DrawEastThenCurve();

        ClickAt(30, 10);

        var expected = CurveModes.FromTangent(
            new Mm2(20_000, 0), Tangent.Along(new Mm2(0, 0), new Mm2(20_000, 0)), new Mm2(30_000, 10_000), Limits);
        var stroke = _roads.CurrentPlanStroke!;
        Assert.Equal(expected[0].End, stroke.Points[^1]);
        Assert.Equal(new PlanSpan(expected[0].Primitive), stroke.Spans[^1]);
        Assert.True(stroke.Spans[^1].IsArc);
    }

    // CA-H051-2: the tangent of an arc is the one it arrives with, not its chord.
    [Fact]
    public void ASecondTangentCurveLeavesAlongTheEndOfTheFirstArc()
    {
        DrawEastThenCurve();
        ClickAt(30, 10);
        var first = _roads.CurrentPlanStroke!;

        ClickAt(20, 20);

        var departure = Tangent.AtEndOf(first.Points[^2], first.Points[^1], first.Spans[^1].Primitive.SagittaMm);
        var expected = CurveModes.FromTangent(first.Points[^1], departure, new Mm2(20_000, 20_000), Limits);
        Assert.Equal(expected[0].Primitive, _roads.CurrentPlanStroke!.Spans[^1].Primitive);
    }

    // CA-H051-2: with no previous tangent it is a straight line.
    [Fact]
    public void TheFirstTangentCurveIsAStraightLine()
    {
        _input.ToggleCurve();
        ClickAt(0, 0);

        ClickAt(10, 10);

        var stroke = _roads.CurrentPlanStroke!;
        Assert.Equal(2, stroke.Points.Count);
        Assert.False(stroke.Spans[0].IsArc);
    }

    // CA-H051-2: over half a turn it takes two arcs, one click and one step.
    [Fact]
    public void ATangentCurveOverHalfATurnIsTwoArcsAndOneStep()
    {
        DrawEastThenCurve();

        ClickAt(10, 10);
        var afterClick = _roads.CurrentStroke.Count;
        _roads.Undo();

        Assert.Equal((4, 2), (afterClick, _roads.CurrentStroke.Count));
        _roads.Redo();
        Assert.Equal(4, _roads.CurrentStroke.Count);
    }

    // CA-H051-2, the geometry 025: a split farther than the reach of the map places nothing.
    [Fact]
    public void ACurveBeyondTheReachPlacesNothing()
    {
        _input = InputWith(Limits with { MaxReachMm = 1_000 });
        DrawEastThenCurve();

        ClickAt(10, 10);

        Assert.Equal(2, _roads.CurrentStroke.Count);
    }

    // CA-H051-2
    [Fact]
    public void ACurveStraightBehindPlacesNothing()
    {
        DrawEastThenCurve();

        ClickAt(5, 0);

        Assert.Equal(2, _roads.CurrentStroke.Count);
    }

    // CA-H051-2: the node spacing is that of the end of the curve.
    [Fact]
    public void ACurveThatEndsTooCloseToTheLastPointPlacesNothing()
    {
        DrawEastThenCurve();

        // Almost straight on, so that the minimum radius does not move the end farther.
        ClickAt(21.5f, 0.05f);

        Assert.Equal(2, _roads.CurrentStroke.Count);
    }

    // CA-H051-3
    [Fact]
    public void InThreePointsTheFirstClickArmsAndTheSecondEnds()
    {
        DrawStartInThreePoints();

        ClickAt(30, 0);
        var armed = (_roads.ArmedControl, _roads.CurrentStroke.Count);
        ClickAt(30, 10);

        var expected = CurveModes.ThreePoints(new Mm2(0, 0), new Mm2(30_000, 0), new Mm2(30_000, 10_000), Limits);
        Assert.Equal(2, expected.Count);
        Assert.Equal((new Mm2(30_000, 0), 1), armed);
        var stroke = _roads.CurrentPlanStroke!;
        Assert.Equal([new Mm2(0, 0), expected[0].End, expected[1].End], stroke.Points);
        Assert.Equal([expected[0].Primitive, expected[1].Primitive], stroke.Spans.Select(span => span.Primitive));
        Assert.Null(_roads.ArmedControl);
    }

    // CA-H051-3: the two arcs are a single step, for undo, redo and stepping back.
    [Fact]
    public void TheTwoArcsOfThreePointsAreOneStep()
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);
        ClickAt(30, 10);

        _roads.Undo();
        var undone = _roads.CurrentStroke.Count;
        _roads.Redo();
        var redone = _roads.CurrentStroke.Count;
        Assert.True(_roads.TryStepBack());

        Assert.Equal((1, 3, 1), (undone, redone, _roads.CurrentStroke.Count));
    }

    // CA-H051-3
    [Fact]
    public void EqualArmsAreASingleArc()
    {
        DrawStartInThreePoints();

        ClickAt(10, 0);
        ClickAt(10, 10);

        Assert.Equal(2, _roads.CurrentStroke.Count);
        Assert.True(_roads.CurrentPlanStroke!.Spans[0].IsArc);
    }

    // CA-H051-3
    [Fact]
    public void CancellingTheGestureDropsItAndSaysSo()
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);

        var cancelled = _input.TryCancelGesture();
        var again = _input.TryCancelGesture();

        Assert.True(cancelled);
        Assert.False(again);
        Assert.Null(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H051-3
    [Fact]
    public void AClickWithNoPointUnderTheCursorDoesNotCompleteTheGesture()
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);
        _ground = null;

        _input.Click(Anywhere, doubleClick: false);

        Assert.NotNull(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H051-3: with no solution nothing is placed, and the gesture waits for another end.
    [Fact]
    public void WithNoSolutionNothingIsPlaced()
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);

        ClickAt(0.0001f, 0);

        Assert.NotNull(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H051-3: changing the tool or an undo leaves no gesture armed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LeavingTheToolOrUndoingDropsTheGesture(bool leaving)
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);

        if (leaving)
        {
            _selector.Select(ToolKind.Terrain);
        }
        else
        {
            _roads.Undo();
        }

        Assert.Null(_roads.ArmedControl);
    }

    // CA-H051-3: a change of mode drops the gesture, and undoing it gives back the mode but not the control.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChangingTheModeDropsTheGestureForGood(bool toStraight)
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);

        Assert.True(toStraight ? _input.ToggleCurve() : _input.ToggleThreePoints());
        var changed = (_roads.ArmedControl, _roads.CurrentStroke.Count);
        _roads.Undo();

        Assert.Equal((null, 1), changed);
        Assert.Equal((PlanShape.Curve, CurveGesture.ThreePoints), (Options.Shape, Options.Gesture));
        Assert.Null(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H051-3: the armed click is the gesture's, not the confirmation on the last point.
    [Fact]
    public void WithTheGestureArmedAClickOnTheLastPointDoesNotConfirm()
    {
        var resolved = Resolved(new Mm2(0, 0), default);
        _input = new RoadToolInput(_selector, _roads, _ => _ground, (_, _) => resolved, curve: Limits);
        var confirmed = 0;
        _input.ConfirmRequested += () => confirmed++;
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        _input.Click(Anywhere, doubleClick: false);
        resolved = Resolved(new Mm2(30_000, 0), default);
        _input.Click(Anywhere, doubleClick: false);

        resolved = Resolved(new Mm2(0, 0), default) with { OnLastPoint = true };
        _input.Click(Anywhere, doubleClick: false);

        Assert.Equal(0, confirmed);
        Assert.NotNull(_roads.ArmedControl);
    }

    // CA-H051-3: finishing with a double click, or confirming with Enter, leaves no gesture.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FinishingOrConfirmingDropsTheGesture(bool doubleClick)
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);

        if (doubleClick)
        {
            _input.Click(Anywhere, doubleClick: true);
        }
        else
        {
            _input.Confirm();
        }

        Assert.Null(_roads.ArmedControl);
    }

    // CA-H051-3: a plan that comes back does not interrupt the stroke in progress, nor its gesture (rule 8).
    [Fact]
    public void APlanThatComesBackKeepsTheGesture()
    {
        DrawStartInThreePoints();
        ClickAt(30, 0);

        _roads.Return([new PlanStroke([new Mm2(0, 50_000), new Mm2(10_000, 50_000)])]);

        Assert.NotNull(_roads.ArmedControl);
    }

    // CA-H051-3: the control point joins nothing, so it is taken from however far; the end is not.
    [Fact]
    public void FromTooFarTheControlArmsAndTheEndDoesNot()
    {
        var resolved = Resolved(new Mm2(0, 0), default);
        _input = new RoadToolInput(_selector, _roads, _ => _ground, (_, _) => resolved, curve: Limits);
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        _input.Click(Anywhere, doubleClick: false);

        resolved = Resolved(new Mm2(30_000, 0), default) with { MustComeCloser = true };
        _input.Click(Anywhere, doubleClick: false);
        resolved = Resolved(new Mm2(30_000, 10_000), default) with { MustComeCloser = true };
        _input.Click(Anywhere, doubleClick: false);

        Assert.Equal(new Mm2(30_000, 0), _roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H051-4
    [Fact]
    public void AnArcTighterThanTheMinimumIsOpenedAndMarkedAdjusted()
    {
        _input = InputWith(new CurveLimits(20_000, ToleranceMm: 1));
        DrawEastThenCurve();

        ClickAt(30, 10);

        var stroke = _roads.CurrentPlanStroke!;
        Assert.True(stroke.Spans[^1].IsAdjusted);
        Assert.NotEqual(new Mm2(30_000, 10_000), stroke.Points[^1]);
    }

    // CA-H051-4: the anchor is of the point clicked; an end that moved is not attached to it.
    [Theory]
    [InlineData(MinRadiusMm, true)]
    [InlineData(20_000, false)]
    public void TheEndOfACurveKeepsItsAnchorOnlyWhereItWasAsked(int minRadiusMm, bool keeps)
    {
        var anchor = new Anchor(AnchorKind.Node, 7);
        var resolved = Resolved(new Mm2(0, 0), default);
        _input = new RoadToolInput(
            _selector, _roads, _ => _ground, (_, _) => resolved, curve: new CurveLimits(minRadiusMm, 1));
        _input.Click(Anywhere, doubleClick: false);
        resolved = Resolved(new Mm2(20_000, 0), default);
        _input.Click(Anywhere, doubleClick: false);
        _input.ToggleCurve();
        resolved = Resolved(new Mm2(30_000, 10_000), anchor);

        _input.Click(Anywhere, doubleClick: false);

        Assert.Equal(keeps ? anchor : default, _roads.CurrentPlanStroke!.Anchors[^1]);
        Assert.True(_roads.CurrentPlanStroke.Spans[^1].IsArc);
    }

    private static MagnetResult Resolved(Mm2 point, Anchor anchor) => new(point, anchor, MagnetTarget.None);

    private RoadToolInput InputWith(CurveLimits? limits) =>
        new(_selector, _roads, _ => _ground, curve: limits);

    private void ClickAt(float x, float z)
    {
        _ground = new Vector3(x, 0, z);
        _input.Click(Anywhere, doubleClick: false);
    }

    // A straight part to the east, (0,0) to (20,0), and then the curve mode.
    private void DrawEastThenCurve()
    {
        ClickAt(0, 0);
        ClickAt(20, 0);
        _input.ToggleCurve();
    }

    private void DrawStartInThreePoints()
    {
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        ClickAt(0, 0);
    }
}
