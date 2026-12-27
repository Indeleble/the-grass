using System;
using System.Linq;
using System.Numerics;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tests.Support;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 048: the curve mode in the valley — its keys, its limits, "back" and the edge of the map.</summary>
public class RoadCurveValleyTests
{
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly ConvertedControls Controls =
        ControlsDataConversion.Convert(BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

    private static readonly ActionResolver Resolver = new(Controls.Catalogue, Controls.Bindings, Controls.MovementKeys);

    // A map of 40 m by 40 m: 80 cells of half a metre.
    private static readonly TerrainHeightLayout Map = new(80, 80, 16, 0.5f);

    private readonly ToolPlan _roads = new(2000);
    private readonly ToolSelector _selector;
    private Vector3? _ground = default(Vector3);
    private RoadToolInput _input;

    public RoadCurveValleyTests()
    {
        _selector = new ToolSelector(_roads, new ToolPlan(2000), Controls.Catalogue.Profiles);
        _input = InputWith(RoadCurves.Of(new PieceRules(), Map));
        _selector.Select(ToolKind.Roads);
    }

    private ToolOptions Options => _selector.Options(ToolKind.Roads);

    // CA-H048-1
    [Fact]
    public void TheKeyMAlternatesStraightAndCurve()
    {
        Assert.True(Press("KeyM", "m"));
        var first = Options.Shape;
        Assert.True(Press("KeyM", "m"));

        Assert.Equal((PlanShape.Curve, PlanShape.Straight), (first, Options.Shape));
    }

    // CA-H048-1
    [Fact]
    public void TheKeyXAlternatesTheTwoCurvesOnlyInCurveMode()
    {
        Assert.False(Press("KeyX", "x"));
        Press("KeyM", "m");
        Assert.True(Press("KeyX", "x"));
        var first = Options.Gesture;
        Assert.True(Press("KeyX", "x"));

        Assert.Equal((CurveGesture.ThreePoints, CurveGesture.Tangent), (first, Options.Gesture));
    }

    // CA-H048-1: the keys are those of the context of Trazar, and no other key is theirs.
    [Fact]
    public void TheKeysOfTheCurveActOnlyWhileDrawingRoads()
    {
        Assert.False(Press("KeyN", "n"));
        _selector.Select(ToolKind.Terrain);

        Assert.False(Press("KeyM", "m"));
        Assert.Equal(PlanShape.Straight, Options.Shape);
    }

    // CA-H048-5
    [Fact]
    public void TheLimitsAreThoseOfTheRoadAndTheReachThatOfTheMap()
    {
        var curves = RoadCurves.Of(new PieceRules(), Map);

        // The diagonal of a map of 40 m: no split on the map is farther than that from its start.
        Assert.Equal(
            new CurveLimits(TestStrokeLimits.MinRadiusMm, TestStrokeLimits.ToleranceMm, 56_569), curves.Limits);
        Assert.Equal(new Mm2(40_000, 40_000), curves.Area.FarCorner);
    }

    // CA-H048-6: half a turn of 5 m of radius that would go 1 m beyond each edge.
    [Theory]
    [InlineData(20, 4, 30, 4)]
    [InlineData(20, 36, 30, 36)]
    [InlineData(4, 20, 4, 30)]
    [InlineData(36, 20, 36, 30)]
    public void ACurveThatLeavesTheMapPlacesNothing(float x, float z, float endX, float endZ)
    {
        DrawFromTheCentreThenCurve(x, z);

        ClickAt(endX, endZ);

        Assert.Equal(2, _roads.CurrentStroke.Count);
    }

    // CA-H048-6: the edge itself is on the map.
    [Fact]
    public void ACurveThatTouchesTheEdgeIsPlaced()
    {
        DrawFromTheCentreThenCurve(20, 5);

        ClickAt(30, 5);

        Assert.Equal(3, _roads.CurrentStroke.Count);
    }

    // CA-H048-6: the minimum radius moves the end of an arc off the map.
    [Fact]
    public void AnArcOpenedOffTheMapPlacesNothing()
    {
        var curves = RoadCurves.Of(new PieceRules(), Map);
        _input = InputWith(curves with { Limits = curves.Limits with { MinRadiusMm = 25_000 } });
        DrawFromTheCentreThenCurve(20, 8);

        ClickAt(24, 8);

        Assert.Equal(2, _roads.CurrentStroke.Count);
    }

    // CA-H048-6: the gesture of three points waits for another end.
    [Fact]
    public void ARefusedEndKeepsTheGestureArmed()
    {
        var curves = RoadCurves.Of(new PieceRules(), Map);
        _input = InputWith(curves with { Limits = curves.Limits with { MinRadiusMm = 100_000 } });
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        ClickAt(2, 2);
        ClickAt(12, 2);

        ClickAt(12, 12);

        Assert.NotNull(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H048-3 (the key): the armed gesture takes "back" and nothing else is done.
    [Theory]
    [InlineData(BackTrigger.Escape)]
    [InlineData(BackTrigger.RightClick)]
    public void BackDropsTheGestureBeforeAnythingElse(BackTrigger trigger)
    {
        _input.ToggleCurve();
        _input.ToggleThreePoints();
        ClickAt(2, 2);
        ClickAt(12, 2);

        _input.Back(trigger, _selector.Back);

        Assert.Null(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
        Assert.Equal(ToolKind.Roads, _selector.Active);

        _input.Back(trigger, _selector.Back);
        Assert.Empty(_roads.CurrentStroke);
    }

    // CA-H048-5
    [Fact]
    public void WithoutCurvesTheKeyOfTheModeDoesNothing()
    {
        _input = InputWith(null);

        Assert.False(Press("KeyM", "m"));
    }

    private RoadToolInput InputWith(RoadCurves? curves) =>
        new(_selector, _roads, _ => _ground, curve: curves?.Limits) { Area = curves?.Area };

    private bool Press(string key, string letter) => _input.KeyPressed(new KeyPress(key, letter), Resolver);

    private void ClickAt(float x, float z)
    {
        _ground = new Vector3(x, 0, z);
        _input.Click(Anywhere, doubleClick: false);
    }

    // A straight part from the middle of the map towards an edge, and then the tangent curve.
    private void DrawFromTheCentreThenCurve(float x, float z)
    {
        ClickAt(20, 20);
        ClickAt(x, z);
        _input.ToggleCurve();
    }
}
