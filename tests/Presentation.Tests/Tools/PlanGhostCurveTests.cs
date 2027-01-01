using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 051c: in curve mode the ghost is the arc the click on that point would place (rule 11).</summary>
public sealed class PlanGhostCurveTests
{
    private const int SpacingMm = 2_000;
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly MagnetCameraPose Camera = new(new Vector3(0, 100, 0), -Vector3.UnitY, 900, 70);
    private static readonly CurveLimits Limits = new(MinRadiusMm: 3_000, ToleranceMm: 1);
    private static readonly RoadCurves Curves = new(Limits, new CurveArea(new Mm2(100_000, 100_000)));

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly PlanMarkModel _model;
    private readonly RoadToolInput _input;
    private MagnetResult _resolved;

    public PlanGhostCurveTests()
    {
        _selector = new ToolSelector(_plan, new ToolPlan(SpacingMm), RoadToolInputTests.Profiles());
        _selector.Select(ToolKind.Roads);
        _model = new PlanMarkModel(_plan, new PieceRules(), InlinePreviewWorker.Instance, _selector) { Curves = Curves };
        _input = new RoadToolInput(_selector, _plan, _ => Vector3.Zero, (_, _) => _resolved, curve: Curves.Limits)
        {
            Area = Curves.Area,
        };
    }

    // CA-H051c-1 and CA-H051c-4: one arc, and two when the turn is over half a turn.
    [Theory]
    [InlineData(60_000, 50_000)]
    [InlineData(30_000, 40_000)]
    public void InTangentCurve_TheGhostIsWhatTheClickPlaces(int xMm, int zMm)
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();

        var ghost = GhostAt(xMm, zMm);
        Click(xMm, zMm);

        Assert.Contains(ghost.WithTheClick.Sections.SelectMany(section => section.Stroke.Primitives.ToArray()),
            primitive => primitive.SagittaMm != 0);
        AssertSameAsThePlan(ghost);
    }

    // CA-H051c-1: a click adjusted to the minimum radius places an end away from the cursor, and so does the ghost,
    // which has lost the anchor the cursor had.
    [Theory]
    [InlineData(AnchorKind.None)]
    [InlineData(AnchorKind.Node)]
    public void AnEndMovedByTheRadius_IsTheOneTheClickPlaces(AnchorKind kind)
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        var asked = Free(41_000, 32_500) with { Anchor = new Anchor(kind, kind == AnchorKind.None ? 0 : 1) };

        var ghost = GhostAt(asked);
        Click(asked);

        Assert.NotEqual(asked.Point, _plan.CurrentStroke[^1]);
        AssertSameAsThePlan(ghost);
    }

    // CA-H051c-1: an end that is where it was asked keeps what it joins.
    [Fact]
    public void AnEndThatDoesNotMove_KeepsItsAnchor()
    {
        var (network, node) = NetworkWithARoadFrom(new Mm2(60_000, 50_000), new Mm2(60_000, 70_000));
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        var asked = Free(60_000, 50_000) with { Anchor = new Anchor(AnchorKind.Node, node), Target = MagnetTarget.Node };

        var ghost = GhostAt(asked, network);
        Click(asked);

        Assert.Contains(
            ghost.WithTheClick.Sections.SelectMany(section => section.Stroke.Points.ToArray()),
            point => point.Anchor == asked.Anchor);
        AssertSameAsThePlan(ghost);
    }

    // CA-H051c-3: on the last point the click confirms, so there is no ghost, however far the radius would open it.
    [Theory]
    [InlineData(PlanShape.Curve, 40_500, 31_000)]
    [InlineData(PlanShape.Curve, 40_100, 30_100)]
    [InlineData(PlanShape.Straight, 43_000, 30_000)]
    public void OnTheLastPoint_ThereIsNoGhost(PlanShape shape, int xMm, int zMm)
    {
        DrawStraightTowardsEast();
        if (shape == PlanShape.Curve)
        {
            _input.ToggleCurve();
        }

        _model.Follow(Free(xMm, zMm) with { OnLastPoint = true }, null);

        Assert.Null(_model.Ghost);
    }

    // CA-H051c-2: an armed gesture takes the click before the confirmation, and its ghost stays.
    [Fact]
    public void OnTheLastPoint_WithTheGestureArmed_TheGhostStays()
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        Click(60_000, 30_000);

        _model.Follow(Free(40_500, 34_000) with { OnLastPoint = true }, null);

        Assert.NotNull(_model.Ghost);
    }

    // CA-H051c-2: without a control point, a straight line.
    [Fact]
    public void InThreePoints_WithNoControl_TheGhostIsStraight()
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        _input.ToggleThreePoints();

        var ghost = GhostAt(60_000, 50_000);

        // The assembler rounds the corner of a straight plan, so it is the plan that says what the straight line is.
        Assert.Equal([new Vector2(40, 30), new Vector2(60, 50)], ghost.Mark.Metres);
        _plan.PlacePoint(60, 50);
        AssertSameAsThePlan(ghost);
    }

    // CA-H051c-2, CA-H051c-5 (armed): the arcs up to the cursor, cut again although the cursor is still.
    [Fact]
    public void InThreePoints_ArmingWithTheCursorStill_CutsTheArcsOfTheClick()
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        GhostAt(60_000, 50_000);
        Click(60_000, 30_000);

        var ghost = GhostAt(60_000, 50_000);
        Click(60_000, 50_000);

        Assert.Equal(2, _model.GhostCuts);
        AssertSameAsThePlan(ghost);
    }

    // Story tools 051b: the ghost knows the join of the two arcs is not a click, as the plan does: a curve whose first
    // half comes out straight, and one whose join is next to its end.
    [Theory]
    [InlineData(41_900, 30_005)]
    [InlineData(61_400, 30_600)]
    public void InThreePoints_TheJoinOfTheArcs_IsTheSameInTheGhostAndInThePlan(int xMm, int zMm)
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        Click(60_000, 30_000);

        var ghost = GhostAt(xMm, zMm);
        Click(xMm, zMm);

        Assert.Equal(4, _plan.CurrentStroke.Count);
        AssertSameAsThePlan(ghost);
    }

    // CA-H051c-5: releasing the gesture brings the straight line back.
    [Fact]
    public void ReleasingTheGesture_WithTheCursorStill_CutsTheStraightLineAgain()
    {
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        Click(60_000, 30_000);
        var armed = GhostAt(60_000, 50_000);

        _input.TryCancelGesture();

        var released = GhostAt(60_000, 50_000);
        Assert.NotSame(armed, released);
        Assert.Equal([new Vector2(40, 30), new Vector2(60, 50)], released.Mark.Metres);
    }

    // CA-H051c-5: the magnet cursor asks again when a gesture is armed, though nothing else changed.
    [Fact]
    public void TheMagnetCursor_FollowsAgainWhenTheGestureIsArmed()
    {
        var cursor = new RoadMagnetCursor(new RoadMagnetCursorSetup(
            new RoadMagnetParameters(12, 3, 1, SpacingMm), _selector, _plan, () => null,
            new MagnetJoinRules(TestStrokeLimits.Junctions, 4_000),
            new ActionResolver(Empty(), [], new HashSet<string>()), _ => new Vector3(60, 0, 50), new BlindScreen(), _model));
        DrawStraightTowardsEast();
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        cursor.Frame(Anywhere, Camera);
        var straight = _model.Ghost;
        Click(60_000, 30_000);

        cursor.Frame(Anywhere, Camera);

        Assert.NotSame(straight, _model.Ghost);
        Assert.Equal(2, _model.GhostCuts);
    }

    // CA-H051c-3: right behind there is no arc; in straight mode the ghost is the same as ever.
    [Fact]
    public void WithNoSolution_ThereIsNoGhost()
    {
        DrawStraightTowardsEast();
        _model.Follow(Free(25_000, 30_000), null);
        Assert.NotNull(_model.Ghost);

        _input.ToggleCurve();
        _model.Follow(Free(25_000, 30_000), null);

        Assert.Null(_model.Ghost);
    }

    // CA-H051c-6: half a turn of 5 m of radius that goes 1 m beyond the edge.
    [Fact]
    public void ACurveThatLeavesTheMap_HasNoGhost()
    {
        _plan.PlacePoint(10, 96);
        _plan.PlacePoint(20, 96);
        _input.ToggleCurve();

        _model.Follow(Free(20_000, 86_000), null);
        Assert.NotNull(_model.Ghost);

        _plan.PlacePoint(30, 96);
        _model.Follow(Free(30_000, 106_000), null);
        Assert.Null(_model.Ghost);
    }

    private void DrawStraightTowardsEast()
    {
        _plan.PlacePoint(20, 30);
        _plan.PlacePoint(40, 30);
    }

    private PlanGhost GhostAt(int xMm, int zMm) => GhostAt(Free(xMm, zMm));

    private PlanGhost GhostAt(MagnetResult resolved, PublishedRoadNetwork? network = null)
    {
        _model.Follow(resolved, network);
        return Assert.IsType<PlanGhost>(_model.Ghost);
    }

    private void Click(int xMm, int zMm) => Click(Free(xMm, zMm));

    private void Click(MagnetResult resolved)
    {
        _resolved = resolved;
        _input.Click(Anywhere, doubleClick: false);
    }

    // A built road, published, and the node where it starts.
    private static (PublishedRoadNetwork Network, long Node) NetworkWithARoadFrom(Mm2 start, Mm2 end)
    {
        var network = new RoadNetwork(4, 4, 32_000);
        var road = network.AddRoad();
        var node = network.AddNode(start, 0);
        var stroke = new Stroke([new StrokePoint(start), new StrokePoint(end)], [default]);
        network.AddSection(new RoadSectionDraft(
            road, node, network.AddNode(end, 0), 0, 4_000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(network));
        registry.Publish(ContextOf(1));
        return (Take(registry.View).Shared<PublishedRoadNetwork>()[0], node.Value);
    }

    private void AssertSameAsThePlan(PlanGhost ghost)
    {
        var rules = new PieceRules();
        var placed = new RoadPlanAssembler(rules.Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt)
            .Assemble([.. _plan.Strokes, _plan.CurrentPlanStroke!]).Plan;

        Assert.Equal(
            placed.Sections.SelectMany(section => section.Stroke.Points.ToArray()),
            ghost.WithTheClick.Sections.SelectMany(section => section.Stroke.Points.ToArray()));
        Assert.Equal(
            placed.Sections.SelectMany(section => section.Stroke.Primitives.ToArray()),
            ghost.WithTheClick.Sections.SelectMany(section => section.Stroke.Primitives.ToArray()));
    }

    private static MagnetResult Free(int xMm, int zMm) =>
        new(new Mm2(xMm, zMm), default, MagnetTarget.None) { PointIndex = -1 };

    private static ActionCatalogue Empty() =>
        new([], [new("global", 1)], [.. RoadToolInputTests.Profiles()], new HashSet<string>());

    // A screen on which nothing is in reach, so the point is the ground as it is.
    private sealed class BlindScreen : IMagnetCursorScreen
    {
        public double MetresPerPixelAtCursor => 0.01;

        public void Aim(ScreenPoint cursor, Vector3 ground)
        {
        }

        public double MetresPerPixelAt(Mm2 point) => 0.01;

        public double? PixelsFromCursor(Mm2 point, int? heightTenthMm) => null;
    }
}
