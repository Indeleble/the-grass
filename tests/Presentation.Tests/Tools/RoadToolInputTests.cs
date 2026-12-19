using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

public class RoadToolInputTests
{
    private const int SpacingMm = 2000;
    private static readonly ScreenPoint Anywhere = new(10, 10);

    private readonly ToolPlan _roads = new(SpacingMm);
    private readonly ToolSelector _selector;
    private Vector3? _ground = new(12.5f, 3f, 40f);
    private readonly RoadToolInput _input;

    public RoadToolInputTests()
    {
        _selector = new ToolSelector(_roads, new ToolPlan(SpacingMm), Profiles());
        _input = new RoadToolInput(_selector, _roads, _ => _ground);
    }

    [Fact]
    public void ClickWithTheRoadsToolDrawing_PlacesAPointAtTheResolvedGround()
    {
        _selector.Select(ToolKind.Roads);

        var acted = _input.Click(Anywhere, doubleClick: false);

        Assert.True(acted);
        var placed = Assert.Single(_roads.CurrentStroke);
        Assert.Equal((12500, 40000), (placed.X, placed.Z));
    }

    [Fact]
    public void ClickWithNoPointUnderTheCursor_PlacesNothing()
    {
        _selector.Select(ToolKind.Roads);
        _ground = null;

        _input.Click(Anywhere, doubleClick: false);

        Assert.Equal(PlanState.Empty, _roads.State);
    }

    [Fact]
    public void ClickWithNoToolOrAnotherTool_DoesNothing()
    {
        var withNone = _input.Click(Anywhere, doubleClick: false);
        _selector.Select(ToolKind.Terrain);
        var withTerrain = _input.Click(Anywhere, doubleClick: false);

        Assert.False(withNone);
        Assert.False(withTerrain);
        Assert.Equal(PlanState.Empty, _roads.State);
    }

    [Fact]
    public void DoubleClick_FinishesTheStrokeWithoutPlacingAnotherPoint()
    {
        _selector.Select(ToolKind.Roads);
        _input.Click(Anywhere, doubleClick: false);
        _ground = new Vector3(30f, 3f, 40f);
        _input.Click(Anywhere, doubleClick: false);

        _input.Click(Anywhere, doubleClick: true);

        Assert.Equal(PlanState.Planned, _roads.State);
        Assert.Equal(2, Assert.Single(_roads.Strokes).Points.Count);
    }

    [Fact]
    public void Enter_FinishesTheStrokeOnlyWithTheRoadsToolDrawing()
    {
        _roads.PlacePoint(1, 1);
        _roads.PlacePoint(30, 1);

        var without = _input.Finish();
        _selector.Select(ToolKind.Roads);
        var with = _input.Finish();

        Assert.False(without);
        Assert.True(with);
        Assert.Equal(PlanState.Planned, _roads.State);
    }

    private static readonly string[] ProfileIds =
    [
        "no_tool", "roads_draw", "roads_edit", "roads_path", "roads_footbridge", "terrain_level",
        "terrain_excavate", "terrain_fill", "terrain_sloped_plane", "terrain_terrace", "terrain_wall",
    ];

    private static List<InputProfile> Profiles() => [.. ProfileIds.Select(id => new InputProfile(id, [id]))];
}
