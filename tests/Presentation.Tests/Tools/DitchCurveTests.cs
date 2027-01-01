using System;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 016f: ditches in curve.</summary>
public class DitchCurveTests
{
    // Along the middle of the row of cells 20, which the harness publishes flat.
    private const float Z = 41;
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly CurveLimits RoadLimits = new(MinRadiusMm: 3_000, ToleranceMm: 1);

    // The ditch input opens no arc: the evaluator does, to the radius of the type, and says so (CE-94).
    private static readonly CurveLimits DitchLimits = new(MinRadiusMm: 0, ToleranceMm: 1);
    private static readonly CurveArea Map = new(new Mm2(200_000, 200_000));

    private readonly DitchHarness _ditch = new();
    private readonly ToolPlan _roads = new(1_000);
    private readonly ToolSelector _selector;
    private readonly RoadToolInput _roadInput;
    private readonly RoadToolInput _input;
    private Vector3? _ground;

    public DitchCurveTests()
    {
        _selector = new ToolSelector(_roads, new ToolPlan(1_000), RoadToolInputTests.Profiles(), _ditch.Plan);
        _roadInput = new RoadToolInput(_selector, _roads, _ => _ground, curve: RoadLimits) { Area = Map };
        _input = DitchInput(Map);
        _selector.Select(ToolKind.Ditches);
    }

    [Fact]
    public void EachToolHasItsOwnModes()
    {
        _selector.Select(ToolKind.Roads);
        Assert.Equal(PlanMode.Straight, _selector.PlanModes?.Mode);

        _selector.Select(ToolKind.Ditches);
        Assert.True(_selector.PlanModes!.Choose(PlanMode.CurveThreePoints));
        _selector.Select(ToolKind.Roads);

        Assert.Same(_roadInput, _selector.PlanModes);
        Assert.Equal(PlanMode.Straight, _selector.PlanModes!.Mode);
        _selector.Select(ToolKind.Terrain);
        Assert.Null(_selector.PlanModes!.Mode);
    }

    [Fact]
    public void ATangentCurveOfADitchIsAnArc_AndStraightAgainIsALine()
    {
        ClickAt(40, Z);
        ClickAt(50, Z);
        Assert.True(_input.ToggleCurve());
        ClickAt(60, Z + 6);
        Assert.True(_input.ToggleCurve());
        ClickAt(70, Z + 6);

        var spans = _ditch.Plan.CurrentPlanStroke!.Spans;
        Assert.Equal([false, true, false], spans.Select(span => span.IsArc));
    }

    [Fact]
    public void AThreePointsCurveOfADitchTakesAControlAndAnEnd()
    {
        ArmAt(50, Z);
        var armed = (_ditch.Plan.ArmedControl, _ditch.Plan.CurrentStroke.Count);

        ClickAt(50, Z + 10);

        Assert.Equal((new Mm2(50_000, 41_000), 1), armed);
        Assert.True(_ditch.Plan.CurrentPlanStroke!.Spans[0].IsArc);
    }

    [Fact]
    public void ACurveThatLeavesTheMapPlacesNothing()
    {
        var input = DitchInput(new CurveArea(new Mm2(200_000, 41_500)));
        input.ToggleCurve();
        ClickAt(input, 40, Z);
        ClickAt(input, 50, Z);

        ClickAt(input, 53, Z + 0.4f);
        var inside = _ditch.Plan.CurrentStroke.Count;
        ClickAt(input, 56, Z + 3);

        Assert.Equal((3, 3), (inside, _ditch.Plan.CurrentStroke.Count));
    }

    // CE-94: the plan keeps what was drawn, and the evaluator opens it.
    [Fact]
    public void ATooTightArcIsAdjustedAndKeepsWhatWasDrawn()
    {
        ClickAt(40, Z);
        ClickAt(50, Z);
        _input.ToggleCurve();
        ClickAt(53, Z + 3);

        for (var frame = 0; frame < 2; frame++)
        {
            _ditch.See();
        }

        var ditch = Assert.Single(_ditch.Controller.Detail!.Traces);
        Assert.Equal(PlanPartClass.Adjusted, ditch.Class);
        Assert.Equal(new Mm2(53_000, 44_000), _ditch.Plan.CurrentStroke[^1]);
    }

    [Theory]
    [InlineData(BackTrigger.Escape)]
    [InlineData(BackTrigger.RightClick)]
    public void BackDropsOnlyTheArmedGesture(BackTrigger trigger)
    {
        ArmAt(50, Z);

        _selector.Back(trigger);

        Assert.Null(_ditch.Plan.ArmedControl);
        Assert.Single(_ditch.Plan.CurrentStroke);
        Assert.Equal(ToolKind.Ditches, _selector.Active);
    }

    [Theory]
    [InlineData(PlanMode.Straight)]
    [InlineData(PlanMode.CurveTangent)]
    [InlineData(PlanMode.CurveThreePoints)]
    public void ThePartsUnderTheCursorAreThoseTheClickPlaces(PlanMode mode)
    {
        ClickAt(40, Z);
        ClickAt(50, Z);
        _input.Choose(mode);
        if (mode == PlanMode.CurveThreePoints)
        {
            Assert.Empty(_input.PartsTo(new Mm2(60_000, 47_000)));
            ClickAt(60, Z);
        }

        var parts = _input.PartsTo(new Mm2(60_000, 47_000));
        var before = _ditch.Plan.CurrentStroke.Count;
        ClickAt(60, Z + 6);

        var stroke = _ditch.Plan.CurrentPlanStroke!;
        Assert.Equal(parts.Select(part => part.End), stroke.Points.Skip(before));
        Assert.Equal(parts.Select(part => part.Primitive), stroke.Spans.Skip(before - 1).Select(span => span.Primitive));
    }

    // A tip on a line between cells would leave a face without a ditch: the curve is fitted to the point beside it.
    [Fact]
    public void ACurveToALineBetweenCells_IsFittedToAPointOffIt()
    {
        ClickAt(41, Z);
        ClickAt(51, Z);
        _input.ToggleCurve();

        var offTheLine = _input.PartsTo(new Mm2(59_999, 47_000)).Select(part => part.Primitive).ToArray();
        ClickAt(60, Z + 6);

        var stroke = _ditch.Plan.CurrentPlanStroke!;
        Assert.Equal(new Mm2(59_999, 47_000), stroke.Points[^1]);
        Assert.Equal(offTheLine, stroke.Spans.Skip(1).Select(span => span.Primitive));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(60, 59_999)]
    [InlineData(200, 199_999)]
    public void APointOnALineBetweenCells_StaysInsideTheMap(float x, int expected)
    {
        ClickAt(x, Z);

        Assert.Equal(new Mm2(expected, 41_000), _ditch.Plan.CurrentStroke[0]);
    }

    [Fact]
    public void TheGhostFollowsTheCurve()
    {
        var feed = new DitchToolFeed(_ditch.Ground.View, _ditch.Controller) { PartsTo = _input.PartsTo };
        var terrain = new TerrainToolFeed(feed, _ditch.Ground.Controller);
        var world = new RoadToolWorld(null, _ => throw new NotSupportedException(), TerrainHarness.Shape, 0);
        var controller = new RoadPlanController(_roads, _ditch.Ground.Capture, _ditch.Ground.Orders, world);
        var roads = new RoadToolFeed(terrain, _ditch.Ground.Capture, controller);
        roads.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        _ditch.Ground.PublishFull();
        ClickAt(40, Z);
        ClickAt(50, Z);
        _input.ToggleCurve();

        feed.PointAt(new Vector3(60, 0, Z + 6));
        for (var frame = 0; frame < 4; frame++)
        {
            feed.Frame(ToolKind.Ditches);
            _ditch.Ground.PublishStep();
            while (roads.TryTakeNext(out var publication))
            {
                roads.Release(publication);
            }
        }

        Assert.True(feed.Ghost!.Strokes[0].Spans[^1].IsArc);
        Assert.NotNull(feed.Ghost.Answer);
    }

    private RoadToolInput DitchInput(CurveArea area) => new(
        _selector, _ditch.Plan, _ => _ground,
        target: new DrawingTarget(ToolKind.Ditches, [SubTool.Ditch]), curve: DitchLimits)
    {
        Area = area,
    };

    private void ArmAt(float x, float z)
    {
        ClickAt(40, Z);
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        ClickAt(x, z);
    }

    private void ClickAt(float x, float z) => ClickAt(_input, x, z);

    private void ClickAt(RoadToolInput input, float x, float z)
    {
        _ground = new Vector3(x, 0, z);
        input.Click(Anywhere, doubleClick: false);
    }
}
