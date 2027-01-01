using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 043: the click takes the resolved point of the magnet and its anchor (rule 11).</summary>
public class RoadToolInputMagnetTests
{
    private const int SpacingMm = 2000;
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly Anchor NodeSeven = new(AnchorKind.Node, 7);

    private readonly ToolPlan _roads = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly RoadToolInput _input;
    private MagnetResult _resolved;

    public RoadToolInputMagnetTests()
    {
        _selector = new ToolSelector(_roads, new ToolPlan(SpacingMm), Profiles());
        _input = new RoadToolInput(_selector, _roads, _ => new Vector3(12.5f, 3f, 40f), (_, _) => _resolved);
        _selector.Select(ToolKind.Roads);
    }

    // CA-H043-5: the click places the resolved point with its anchor, not the ground.
    [Fact]
    public void ClickEngagedToANode_PlacesTheNodeWithItsAnchor()
    {
        _resolved = new MagnetResult(new Mm2(10_001, 39_999), NodeSeven, MagnetTarget.Node) { PointIndex = -1 };

        _input.Click(Anywhere, doubleClick: false);

        var stroke = _roads.CurrentPlanStroke!;
        Assert.Equal([new Mm2(10_001, 39_999)], stroke.Points);
        Assert.Equal([NodeSeven], stroke.Anchors);
    }

    // CA-H043-4: a click that would join from too far places nothing ("come closer to join").
    [Fact]
    public void ClickThatMustComeCloser_PlacesNothing()
    {
        _resolved = new MagnetResult(new Mm2(12_500, 40_000), default, MagnetTarget.None) { MustComeCloser = true };

        var acted = _input.Click(Anywhere, doubleClick: false);

        Assert.True(acted);
        Assert.Equal(PlanState.Empty, _roads.State);
    }

    // CA-H043-6: with the plan finished, a click on the end of a stroke continues it.
    [Fact]
    public void PlannedClickOnTheEndOfAStroke_ReopensItFromThatEnd()
    {
        var stroke = Finished(new Mm2(0, 0), new Mm2(20_000, 0));
        _resolved = new MagnetResult(new Mm2(20_000, 0), default, MagnetTarget.PlanPoint) { Stroke = stroke, PointIndex = 1 };

        _input.Click(Anywhere, doubleClick: false);

        Assert.Equal(PlanState.Drawing, _roads.State);
        Assert.Empty(_roads.Strokes);
        Assert.Equal(stroke.Points, _roads.CurrentStroke);
    }

    // CA-H043-6: from its start, the stroke is reopened reversed.
    [Fact]
    public void PlannedClickOnTheStartOfAStroke_ReopensItReversed()
    {
        var stroke = Finished(new Mm2(0, 0), new Mm2(20_000, 0));
        _resolved = new MagnetResult(new Mm2(0, 0), default, MagnetTarget.PlanPoint) { Stroke = stroke, PointIndex = 0 };

        _input.Click(Anywhere, doubleClick: false);

        Assert.Equal(stroke.Points.Reverse(), _roads.CurrentStroke);
    }

    // CA-H043-6: on a middle point or a span of a stroke, a new stroke starts at that exact point.
    [Theory]
    [InlineData(1, 20_000, 0)]
    [InlineData(-1, 10_000, 0)]
    public void PlannedClickInsideAStroke_StartsANewStrokeThere(int pointIndex, int x, int z)
    {
        var stroke = Finished(new Mm2(0, 0), new Mm2(20_000, 0), new Mm2(20_000, 20_000));
        var target = pointIndex < 0 ? MagnetTarget.PlanSpan : MagnetTarget.PlanPoint;
        _resolved = new MagnetResult(new Mm2(x, z), default, target) { Stroke = stroke, PointIndex = pointIndex };

        _input.Click(Anywhere, doubleClick: false);

        Assert.Same(stroke, Assert.Single(_roads.Strokes));
        Assert.Equal([new Mm2(x, z)], _roads.CurrentStroke);
    }

    // CA-H043-5 (CU-07): drawing, a click on the end of another stroke places a point there, joined by the millimetre.
    [Fact]
    public void DrawingClickOnTheEndOfAnotherStroke_PlacesThePoint()
    {
        var stroke = Finished(new Mm2(0, 0), new Mm2(20_000, 0));
        _roads.PlacePoint(20, 20);
        _resolved = new MagnetResult(new Mm2(20_000, 0), default, MagnetTarget.PlanPoint) { Stroke = stroke, PointIndex = 1 };

        _input.Click(Anywhere, doubleClick: false);

        Assert.Single(_roads.Strokes);
        Assert.Equal([new Mm2(20_000, 20_000), new Mm2(20_000, 0)], _roads.CurrentStroke);
    }

    private PlanStroke Finished(params Mm2[] points)
    {
        foreach (var point in points)
        {
            _roads.PlacePoint(point.X / 1000.0, point.Z / 1000.0);
        }

        _roads.FinishStroke();
        return _roads.Strokes[^1];
    }

    private static readonly string[] ProfileIds =
    [
        "no_tool", "roads_draw", "roads_edit", "roads_path", "roads_footbridge", "terrain_level",
        "terrain_excavate", "terrain_fill", "terrain_sloped_plane", "terrain_terrace", "terrain_wall",
        "ditches_ditch",
    ];

    private static List<InputProfile> Profiles() => [.. ProfileIds.Select(id => new InputProfile(id, [id]))];
}
