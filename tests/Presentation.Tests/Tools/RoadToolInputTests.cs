using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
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

    // CA-H081a-1: Enter asks to confirm once, the same as the button, and only with the roads tool drawing.
    [Fact]
    public void Enter_AsksToConfirmOnceOnlyWithTheRoadsToolDrawing()
    {
        var asked = 0;
        _input.ConfirmRequested += () => asked++;
        _roads.PlacePoint(1, 1);
        _roads.PlacePoint(30, 1);

        var without = _input.Confirm();
        var askedWithout = asked;
        _selector.Select(ToolKind.Roads);
        var with = _input.Confirm();

        Assert.Equal((false, 0), (without, askedWithout));
        Assert.Equal((true, 1), (with, asked));
    }

    // CA-H081a-2: a click on the last point of the stroke in progress confirms and places no point.
    [Fact]
    public void ClickOnTheLastPoint_ConfirmsAndPlacesNoPoint()
    {
        var input = WithResolved(_ => new MagnetResult(new Mm2(12_500, 40_000), default, MagnetTarget.None) { OnLastPoint = true });
        var asked = 0;
        input.ConfirmRequested += () => asked++;
        _selector.Select(ToolKind.Roads);
        _roads.PlacePoint(12.5, 40);

        var acted = input.Click(Anywhere, doubleClick: false);

        Assert.True(acted);
        Assert.Equal(1, asked);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H081a-2 [PREGUNTA: aplicada la recomendada]: with the magnet off, the click 1 mm short of the spacing from
    // the last point confirms too.
    [Fact]
    public void WithTheMagnetOff_ClickJustShortOfTheSpacing_Confirms()
    {
        var magnet = new RoadMagnet(new RoadMagnetParameters(10, 5, 1, SpacingMm), _roads, () => null);
        var input = WithResolved(ground => magnet.Resolve(ground.X, ground.Z, FarScreen.Instance, isOn: false));
        var asked = 0;
        input.ConfirmRequested += () => asked++;
        _selector.Select(ToolKind.Roads);
        _roads.PlacePoint(12.5, 40);
        _ground = new Vector3(12.5f, 3f, 41.999f);

        input.Click(Anywhere, doubleClick: false);

        Assert.Equal(1, asked);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H081a-3: the second press of a double click finishes the stroke without confirming.
    [Fact]
    public void DoubleClickOnTheLastPoint_FinishesWithoutConfirming()
    {
        var input = WithResolved(_ => new MagnetResult(new Mm2(12_500, 40_000), default, MagnetTarget.None) { OnLastPoint = true });
        var asked = 0;
        input.ConfirmRequested += () => asked++;
        _selector.Select(ToolKind.Roads);
        _roads.PlacePoint(12.5, 40);
        _roads.PlacePoint(30, 40);

        input.Click(Anywhere, doubleClick: true);

        Assert.Equal(0, asked);
        Assert.Equal(PlanState.Planned, _roads.State);
    }

    // CA-H081a-3: with no stroke in progress, a click on the end of a finished stroke continues it; it confirms nothing.
    [Fact]
    public void ClickOnTheEndOfAFinishedStroke_DoesNotConfirm()
    {
        var magnet = new RoadMagnet(new RoadMagnetParameters(10, 5, 1, SpacingMm), _roads, () => null);
        var input = WithResolved(ground => magnet.Resolve(ground.X, ground.Z, FarScreen.Instance, isOn: true));
        var asked = 0;
        input.ConfirmRequested += () => asked++;
        _selector.Select(ToolKind.Roads);
        _roads.PlacePoint(1, 40);
        _roads.PlacePoint(12.5, 40);
        _roads.FinishStroke();

        input.Click(Anywhere, doubleClick: false);

        Assert.Equal(0, asked);
        Assert.Equal(PlanState.Drawing, _roads.State);
    }

    private RoadToolInput WithResolved(System.Func<Vector3, MagnetResult> resolve) =>
        new(_selector, _roads, _ => _ground, (_, ground) => resolve(ground));

    // A screen on which everything is far away: only the node spacing engages.
    private sealed class FarScreen : IMagnetScreen
    {
        public static readonly FarScreen Instance = new();

        public double MetresPerPixelAtCursor => 0.5;

        public double? PixelsFromCursor(Mm2 point, int? heightTenthMm) => 1000;
    }

    private static readonly string[] ProfileIds =
    [
        "no_tool", "roads_draw", "roads_edit", "roads_path", "roads_footbridge", "terrain_level",
        "terrain_excavate", "terrain_fill", "terrain_sloped_plane", "terrain_terrace", "terrain_wall",
        "ditches_ditch",
    ];

    internal static List<InputProfile> Profiles() => [.. ProfileIds.Select(id => new InputProfile(id, [id]))];
}
