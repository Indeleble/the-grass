using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tests.Support;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 111: the click and Enter draw and confirm footbridges, always straight and of two ends.</summary>
public sealed class FootbridgeDrawInputTests
{
    private const int SpacingMm = 2_000;
    private const int FootbridgeSubTool = 4;
    private const int DrawSubTool = 1;
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly MagnetCameraPose Camera = new(new Vector3(0, 100, 0), -Vector3.UnitY, 900, 70);
    private static readonly CurveLimits Limits = new(MinRadiusMm: 3_000, ToleranceMm: 1);
    private static readonly RoadCurves Curves = new(Limits, new CurveArea(new Mm2(100_000, 100_000)));

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly RoadToolInput _input;
    private MagnetResult _resolved;

    public FootbridgeDrawInputTests()
    {
        _selector = new ToolSelector(_plan, new ToolPlan(SpacingMm), RoadToolInputTests.Profiles());
        _plan.LayFootbridges(new FootbridgeDrawing(
            () => _selector.ActiveSubTool == SubTool.Footbridge, EndHeightMm: 500, _ => 0));
        _input = new RoadToolInput(_selector, _plan, _ => Vector3.Zero, (_, _) => _resolved, curve: Limits)
        {
            Area = Curves.Area,
        };
        _selector.Select(ToolKind.Roads);
    }

    // Criteria 1 and 4: the second click ends the stroke, which is a footbridge of two points.
    [Fact]
    public void TwoClicks_DrawAFinishedFootbridgeOfTwoPoints()
    {
        Choose(FootbridgeSubTool);

        Click(10_000, 10_000);
        Click(20_000, 10_000);

        var stroke = Assert.Single(_plan.Strokes);
        Assert.Equal([new Mm2(10_000, 10_000), new Mm2(20_000, 10_000)], stroke.Points);
        Assert.NotNull(stroke.Footbridge);
        Assert.Equal(PlanState.Planned, _plan.State);
    }

    // Criterion 1
    [Fact]
    public void Enter_AsksToConfirmTheFootbridge()
    {
        var asked = 0;
        _input.ConfirmRequested += () => asked++;
        Choose(FootbridgeSubTool);
        Click(10_000, 10_000);
        Click(20_000, 10_000);

        Assert.True(_input.Confirm());

        Assert.Equal(1, asked);
    }

    [Fact]
    public void AThirdClick_StartsAnotherFootbridge()
    {
        Choose(FootbridgeSubTool);
        Click(10_000, 10_000);
        Click(20_000, 10_000);

        Click(20_000, 30_000);

        Assert.Equal(2, Assert.Single(_plan.Strokes).Points.Count);
        Assert.Equal([new Mm2(20_000, 30_000)], _plan.CurrentStroke);
    }

    [Fact]
    public void ASecondClickTooCloseToTheFirstEnd_LeavesItWaiting()
    {
        Choose(FootbridgeSubTool);
        Click(10_000, 10_000);

        Click(10_500, 10_000);

        Assert.Empty(_plan.Strokes);
        Assert.Equal([new Mm2(10_000, 10_000)], _plan.CurrentStroke);
    }

    // A finished stroke of two points is not continued: a third one would lie on the ground.
    [Theory]
    [InlineData(FootbridgeSubTool)]
    [InlineData(DrawSubTool)]
    public void AClickOnTheEndOfAFootbridge_DoesNotReopenIt(int subTool)
    {
        Choose(FootbridgeSubTool);
        Click(10_000, 10_000);
        Click(20_000, 10_000);
        Choose(subTool);

        ClickOnEnd(_plan.Strokes[0]);

        Assert.Equal(2, Assert.Single(_plan.Strokes).Points.Count);
        Assert.Equal([new Mm2(20_000, 10_000)], _plan.CurrentStroke);
    }

    [Fact]
    public void WithTheFootbridge_AClickOnTheEndOfARoad_StartsAFootbridgeThere()
    {
        Click(10_000, 10_000);
        Click(20_000, 10_000);
        _plan.FinishStroke();
        Choose(FootbridgeSubTool);

        ClickOnEnd(_plan.Strokes[0]);
        Click(30_000, 10_000);

        Assert.Equal(2, _plan.Strokes.Count);
        Assert.Null(_plan.Strokes[0].Footbridge);
        Assert.NotNull(_plan.Strokes[1].Footbridge);
        Assert.Equal([new Mm2(20_000, 10_000), new Mm2(30_000, 10_000)], _plan.Strokes[1].Points);
    }

    // Criterion 4: the curve mode left on in Draw does not reach the footbridge.
    [Theory]
    [InlineData(CurveGesture.Tangent)]
    [InlineData(CurveGesture.ThreePoints)]
    public void WithCurvesChosenInDraw_AFootbridgeIsStillStraight(CurveGesture gesture)
    {
        ChooseCurves(gesture);
        Choose(FootbridgeSubTool);

        Click(10_000, 10_000);
        Click(20_000, 25_000);

        Assert.Null(_plan.ArmedControl);
        var stroke = Assert.Single(_plan.Strokes);
        Assert.Equal([new Mm2(10_000, 10_000), new Mm2(20_000, 25_000)], stroke.Points);
        Assert.False(stroke.HasArcs);
    }

    [Fact]
    public void TheFootbridge_OffersNoModeInPlan_AndItsKeysDoNothing()
    {
        Choose(FootbridgeSubTool);

        Assert.Null(_input.Mode);
        Assert.False(_input.Choose(PlanMode.CurveTangent));
        Assert.False(_input.ToggleCurve());
        Assert.False(_input.ToggleThreePoints());
        Assert.Equal(PlanShape.Straight, _selector.Options(ToolKind.Roads).Shape);
    }

    [Theory]
    [InlineData(CurveGesture.Tangent)]
    [InlineData(CurveGesture.ThreePoints)]
    public void WithCurvesChosenInDraw_TheGhostOfAFootbridgeIsStraight(CurveGesture gesture)
    {
        var model = new PlanMarkModel(_plan, new FootbridgePieceRules(), InlinePreviewWorker.Instance, _selector)
        {
            Curves = Curves,
        };
        ChooseCurves(gesture);
        Choose(FootbridgeSubTool);
        Click(10_000, 10_000);

        model.Follow(Free(20_000, 25_000), null);

        Assert.Equal([new Mm2(10_000, 10_000), new Mm2(20_000, 25_000)], model.Ghost?.Added.Points);
    }

    // Criterion 2
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheMagnet_EngagesWithTheFootbridge(bool curvesChosenInDraw)
    {
        if (curvesChosenInDraw)
        {
            ChooseCurves(CurveGesture.ThreePoints);
        }

        Click(10_000, 10_000);
        Click(30_000, 10_000);
        _plan.FinishStroke();
        Choose(FootbridgeSubTool);
        Click(30_000, 40_000);
        var cursor = MagnetCursor();

        cursor.Frame(Anywhere, Camera);

        var shown = Assert.IsType<MagnetMark>(cursor.Shown);
        Assert.Equal(new Mm2(30_000, 10_000), shown.Point);
        Assert.NotNull(shown.Announcement);
    }

    // Criterion 3: the keys of the magnet of the real controls work with the footbridge.
    [Theory]
    [InlineData("KeyI", "i", InputGesture.Press, RoadMagnetCursor.ToggleAction)]
    [InlineData("AltLeft", "", InputGesture.Hold, RoadMagnetCursor.SuspendAction)]
    public void BaseData_TheFootbridgeProfile_HasTheKeysOfTheMagnet(
        string key, string letter, InputGesture gesture, string expected)
    {
        var profile = Controls.Catalogue.Profiles.Single(p => p.Id == "roads_footbridge");

        Assert.Contains("draw", profile.Contexts);
        Assert.True(Resolver.TryResolve(profile, new KeyPress(key, letter), gesture, Always.Met, out var action));
        Assert.Equal(expected, action);
    }

    private static readonly ConvertedControls Controls =
        ControlsDataConversion.Convert(BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

    private static readonly ActionResolver Resolver = new(Controls.Catalogue, Controls.Bindings, Controls.MovementKeys);

    private void Choose(int subTool) => Assert.True(_selector.SelectSubTool(subTool));

    private void ChooseCurves(CurveGesture gesture)
    {
        var options = _selector.Options(ToolKind.Roads);
        Assert.True(_input.ToggleCurve());
        if (options.Gesture != gesture)
        {
            Assert.True(_input.ToggleThreePoints());
        }
    }

    private void Click(int xMm, int zMm)
    {
        _resolved = Free(xMm, zMm);
        _input.Click(Anywhere, doubleClick: false);
    }

    private void ClickOnEnd(PlanStroke stroke)
    {
        _resolved = new MagnetResult(stroke.Points[^1], default, MagnetTarget.PlanPoint)
        {
            Stroke = stroke,
            PointIndex = stroke.Points.Count - 1,
        };
        _input.Click(Anywhere, doubleClick: false);
    }

    private static MagnetResult Free(int xMm, int zMm) =>
        new(new Mm2(xMm, zMm), default, MagnetTarget.None) { PointIndex = -1 };

    // Half a metre from the end at (30 m, 10 m) of the road, seen from straight above.
    private RoadMagnetCursor MagnetCursor() => new(new RoadMagnetCursorSetup(
        new RoadMagnetParameters(12, 5, 1, SpacingMm),
        _selector,
        _plan,
        () => null,
        new MagnetJoinRules(TestStrokeLimits.Junctions, 4_000),
        Resolver,
        _ => new Vector3(30.5f, 0, 10),
        new FromAbove()));

    private sealed class FromAbove : IMagnetCursorScreen
    {
        private const double MetresAPixel = 0.25;
        private Vector3 _ground;

        public double MetresPerPixelAtCursor => MetresAPixel;

        public void Aim(ScreenPoint cursor, Vector3 ground) => _ground = ground;

        public double MetresPerPixelAt(Mm2 point) => MetresAPixel;

        public double? PixelsFromCursor(Mm2 point, int? heightTenthMm) =>
            Vector2.Distance(new(point.X / 1000f, point.Z / 1000f), new(_ground.X, _ground.Z)) / MetresAPixel;
    }
}
