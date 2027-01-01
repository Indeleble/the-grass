using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 045: the magnet under the cursor of the valley, its ring, its announcement and Alt (rule 11).</summary>
public partial class RoadMagnetCursorTests
{
    private const int SpacingMm = 2000;
    private const double SnapPx = 12;
    private const double MaxSnapM = 5;
    private const double MaxLayoutMPerPx = 1;
    private const double NearMPerPx = 0.25;
    private const int WidthMm = 4000;

    private static readonly RoadMagnetParameters Parameters = new(SnapPx, MaxSnapM, MaxLayoutMPerPx, SpacingMm);
    private static readonly ScreenPoint Cursor = new(400, 300);
    private static readonly MagnetCameraPose Camera = new(new Vector3(0, 100, 0), new Vector3(0, -1, 0), 600, 70);

    // Half a metre from the end (30 m, 10 m) of a finished stroke of the plan: it engages that end.
    private static readonly Vector3 NearTheEnd = new(30.5f, 0, 10);
    private static readonly Vector3 FarFromAll = new(80, 0, 80);

    private static readonly KeyPress KeyI = new("KeyI", "i");
    private static readonly KeyPress AltLeft = new("AltLeft", string.Empty);

    private readonly ToolPlan _roads = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly FlatScreen _screen = new();
    private readonly RoadMagnetCursor _cursor;
    private static readonly MagnetJoinRules JoinRules = new(TestStrokeLimits.Junctions, WidthMm);

    private Vector3? _ground = NearTheEnd;
    private int _groundAsked;
    private PlanMarkModel? _marks;

    public RoadMagnetCursorTests()
    {
        _selector = new ToolSelector(_roads, new ToolPlan(SpacingMm), Profiles());
        _roads.PlacePoint(10, 10);
        _roads.PlacePoint(30, 10);
        _roads.FinishStroke();
        _selector.Select(ToolKind.Roads);
        _cursor = new RoadMagnetCursor(new RoadMagnetCursorSetup(
            Parameters, _selector, _roads, () => null, JoinRules, Resolver(), _ => { _groundAsked++; return _ground; }, _screen));
    }

    // CA-H045-2: with an anchor, the ring at the point it joins, and the announcement of the 044.
    [Fact]
    public void Frame_CursorNearTheEndOfAStroke_ShowsTheRingAtTheEndAndAnnouncesExtend()
    {
        var changed = _cursor.Frame(Cursor, Camera);

        Assert.True(changed);
        var shown = Assert.IsType<MagnetMark>(_cursor.Shown);
        Assert.Equal(new Mm2(30_000, 10_000), shown.Point);
        Assert.Equal(3.0, shown.RingRadiusM!.Value, precision: 9);
        Assert.Equal(MagnetJoin.Extend, shown.Announcement!.Join);
    }

    // CA-H045-2: without an anchor, neither ring nor announcement.
    [Fact]
    public void Frame_NothingInReach_ShowsNothing()
    {
        _ground = FarFromAll;

        _cursor.Frame(Cursor, Camera);

        Assert.Null(_cursor.Shown);
    }

    // CA-H045-1: without a point under the cursor there is no ring nor announcement.
    [Fact]
    public void Frame_NoGroundUnderTheCursor_ShowsNothing()
    {
        _cursor.Frame(Cursor, Camera);
        _ground = null;

        var changed = _cursor.Frame(new ScreenPoint(10, 10), Camera);

        Assert.True(changed);
        Assert.Null(_cursor.Shown);
    }

    // CA-H045-1: off the valley, nothing either, and the ground is not asked.
    [Fact]
    public void Frame_CursorOffTheValley_ShowsNothingWithoutAskingTheGround()
    {
        _cursor.Frame(null, Camera);

        Assert.Null(_cursor.Shown);
        Assert.Equal(0, _groundAsked);
    }

    // CA-H045-1: only the roads tool drawing asks for the point.
    [Fact]
    public void Frame_NoToolOpen_ShowsNothing()
    {
        _selector.Exit();

        _cursor.Frame(Cursor, Camera);

        Assert.Null(_cursor.Shown);
        Assert.Equal(0, _groundAsked);
    }

    // CA-H045-1: a frame where nothing moved asks nothing.
    [Fact]
    public void Frame_NothingMoved_DoesNotAskAgain()
    {
        _cursor.Frame(Cursor, Camera);

        var changed = _cursor.Frame(Cursor, Camera);

        Assert.False(changed);
        Assert.Equal(1, _groundAsked);
    }

    // CA-H045-1: the cursor, the camera and the plan each ask again.
    [Fact]
    public void Frame_CursorCameraOrPlanMoved_AsksAgain()
    {
        _cursor.Frame(Cursor, Camera);
        _cursor.Frame(new ScreenPoint(401, 300), Camera);
        _cursor.Frame(new ScreenPoint(401, 300), Camera with { Position = new Vector3(1, 100, 0) });
        _roads.PlacePoint(50, 50);
        _cursor.Frame(new ScreenPoint(401, 300), Camera with { Position = new Vector3(1, 100, 0) });

        Assert.Equal(4, _groundAsked);
    }

    // CA-H045-1: resizing the window or changing the field of view moves the pixels under a still cursor.
    [Fact]
    public void Frame_ViewHeightOrFieldOfViewChanged_AsksAgain()
    {
        _cursor.Frame(Cursor, Camera);
        _cursor.Frame(Cursor, Camera with { ViewHeightPx = 900 });
        _cursor.Frame(Cursor, Camera with { ViewHeightPx = 900, FieldOfViewDeg = 50 });

        Assert.Equal(3, _groundAsked);
    }

    // CA-H045-1: no memory reserved in a frame where nothing moved.
    [Fact]
    public void Frame_NothingMoved_ReservesNoMemory()
    {
        _cursor.Frame(Cursor, Camera);
        _cursor.Frame(Cursor, Camera);

        var before = GC.GetAllocatedBytesForCurrentThread();
        _cursor.Frame(Cursor, Camera);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(before, after);
    }

    // CA-H045-2: the smaller of the pixels in metres and the cap, never less than the spacing.
    [Theory]
    [InlineData(0.25, 3.0)]
    [InlineData(0.1, 2.0)]
    [InlineData(1.0, 5.0)]
    [InlineData(0.5, 5.0)]
    public void RingRadius_IsTheReachOfTheMagnetAtThePoint(double metresPerPixel, double expectedM)
    {
        Assert.Equal(expectedM, RoadMagnetCursor.RingRadiusM(Parameters, metresPerPixel), precision: 9);
    }

    // The ring is measured at the point it joins, not at the cursor.
    [Fact]
    public void Frame_RingRadius_UsesTheScaleAtTheJoinedPoint()
    {
        _screen.AtPoint[new Mm2(30_000, 10_000)] = 0.3;

        _cursor.Frame(Cursor, Camera);

        Assert.Equal(3.6, _cursor.Shown!.RingRadiusM!.Value, precision: 9);
    }

    // CA-H045-2 (CA-H044): from too far, "come closer to join" with no ring.
    [Fact]
    public void Frame_TooFarToJoin_AnnouncesComeCloserWithoutARing()
    {
        _screen.MetresPerPixel = 1.01;

        _cursor.Frame(Cursor, Camera);

        var shown = Assert.IsType<MagnetMark>(_cursor.Shown);
        Assert.Null(shown.RingRadiusM);
        Assert.Equal(MagnetJoin.ZoomInToJoin, shown.Announcement!.Join);
    }

    // CA-H045-3: while "suspend magnet" is held nothing engages; released, it engages again.
    [Fact]
    public void SuspendHeld_NothingEngages_AndReleasedItEngagesAgain()
    {
        _cursor.Frame(Cursor, Camera);

        _cursor.KeyChanged(AltLeft, down: true);
        var whileHeld = _cursor.Frame(Cursor, Camera);
        var heldShown = _cursor.Shown;
        var heldClick = _cursor.ResolveAt(Cursor, NearTheEnd);
        _cursor.KeyChanged(AltLeft, down: false);
        _cursor.Frame(Cursor, Camera);

        Assert.True(whileHeld);
        Assert.Null(heldShown);
        Assert.Equal(MagnetTarget.None, heldClick.Target);
        Assert.NotNull(_cursor.Shown);
        Assert.True(_cursor.IsOn);
    }

    // CA-H045-3: Alt is a state, not a modifier (camera and controls, rule 15): held with Ctrl or Shift it still
    // suspends; AltGr of a Spanish keyboard arrives as the right Alt with Ctrl.
    [Theory]
    [InlineData("AltLeft", KeyModifiers.Ctrl)]
    [InlineData("AltLeft", KeyModifiers.Shift)]
    [InlineData("AltRight", KeyModifiers.Ctrl)]
    public void SuspendHeld_WithCtrlOrShift_StillSuspends(string key, KeyModifiers modifiers)
    {
        _cursor.KeyChanged(new KeyPress(key, string.Empty, modifiers), down: true);

        Assert.False(_cursor.IsOn);
    }

    // CA-H045-3: losing the focus releases "suspend magnet" (camera and controls, edge cases).
    [Fact]
    public void ReleaseAll_EndsTheSuspension()
    {
        _cursor.KeyChanged(AltLeft, down: true);

        _cursor.ReleaseAll();

        Assert.True(_cursor.IsOn);
    }

    // CA-H045-3: "toggle magnet" turns it off and on (the alternative to holding, rule 2c).
    [Fact]
    public void Toggle_TurnsTheMagnetOffAndOn()
    {
        _cursor.KeyChanged(KeyI, down: true);
        _cursor.KeyChanged(KeyI, down: false);
        var off = _cursor.IsOn;
        var optionOff = _selector.Options(ToolKind.Roads).Magnet;
        _cursor.Frame(Cursor, Camera);
        var shownOff = _cursor.Shown;
        _cursor.KeyChanged(KeyI, down: true);

        Assert.False(off);
        Assert.False(optionOff);
        Assert.Null(shownOff);
        Assert.True(_cursor.IsOn);
    }

    // CA-H045-3 (rule 9): closing and opening the tool brings the magnet back on.
    [Fact]
    public void Toggle_ThenCloseAndOpenTheTool_TheMagnetIsOnAgain()
    {
        _cursor.KeyChanged(KeyI, down: true);

        _selector.Exit();
        _selector.Select(ToolKind.Roads);

        Assert.True(_cursor.IsOn);
    }

    // CA-H045-3: the actions are those of the draw context; with no tool the key does nothing.
    [Fact]
    public void Toggle_WithNoToolOpen_DoesNothing()
    {
        _selector.Exit();

        _cursor.KeyChanged(KeyI, down: true);

        Assert.True(_selector.Options(ToolKind.Roads).Magnet);
    }

    // CA-H046b-1: the resolved point is given every frame, also where the magnet engages nothing.
    [Fact]
    public void Frame_NothingInReach_StillGivesTheResolvedPoint()
    {
        _ground = FarFromAll;

        _cursor.Frame(Cursor, Camera);

        var resolved = Assert.IsType<MagnetResult>(_cursor.Resolved);
        Assert.Equal(new Mm2(80_000, 80_000), resolved.Point);
        Assert.Equal(MagnetTarget.None, resolved.Target);
        Assert.Null(_cursor.Shown);
    }

    // CA-H046b-1: the ghost of the model follows the resolved point.
    [Fact]
    public void Frame_WithAStrokeInProgress_TheGhostGoesToTheResolvedPoint()
    {
        var cursor = CursorWithTheGhost();
        _roads.PlacePoint(50, 50);
        _ground = FarFromAll;

        cursor.Frame(Cursor, Camera);

        Assert.Equal([new Vector2(50, 50), new Vector2(80, 80)], _marks!.Ghost?.Mark.Metres);
    }

    // CA-H046b-1 (rule 11, previa r584 m4): out of Roads/Draw the click places no road, so there is no ghost.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Frame_OutOfDrawing_LeavesNoGhost(bool closeTheTool)
    {
        var cursor = CursorWithTheGhost();
        _roads.PlacePoint(50, 50);
        _ground = FarFromAll;
        cursor.Frame(Cursor, Camera);

        if (closeTheTool)
        {
            _selector.Exit();
        }
        else
        {
            _selector.SelectSubTool(2);
        }

        cursor.Frame(Cursor, Camera);

        Assert.Null(cursor.Resolved);
        Assert.Null(_marks!.Ghost);
    }

    // CA-H046b-1: with the cursor still, the ghost is neither cut again nor is memory reserved.
    [Fact]
    public void Frame_NothingMoved_WithTheGhost_CutsNothingAndReservesNoMemory()
    {
        var cursor = CursorWithTheGhost();
        _roads.PlacePoint(50, 50);
        _ground = FarFromAll;
        cursor.Frame(Cursor, Camera);
        _ = _marks!.Ghost;
        cursor.Frame(Cursor, Camera);
        _ = _marks.Ghost;
        var cuts = _marks.GhostCuts;

        var before = GC.GetAllocatedBytesForCurrentThread();
        cursor.Frame(Cursor, Camera);
        _ = _marks.Ghost;
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(before, after);
        Assert.Equal(cuts, _marks.GhostCuts);
        Assert.Equal(1, cuts);
    }

    // CA-H046b-5: the announcement reads the plan of the ghost, fitted: a T 25° south of the line of a stroke next
    // to its rounded bend joins on the plan of the tool (roads of 1.5 m: 20° at least), where the corner as drawn,
    // with an arc fitted through it that leaves the foot turned south, would leave too narrow an angle.
    [Fact]
    public void Frame_OnTheLineNextToARoundedBend_AnnouncesWithThePlanOfTheGhost()
    {
        var cursor = CursorWithTheGhost();
        _roads.PlacePoint(100, 100);
        _roads.PlacePoint(120, 100);
        _roads.PlacePoint(120 + (20 * Math.Cos(Math.PI / 3)), 100 - (20 * Math.Sin(Math.PI / 3)));
        _roads.FinishStroke();
        var radians = -25 * Math.PI / 180;
        // 4 m: past the 3 m the magnet reaches, so the cursor engages the line and not this point.
        _roads.PlacePoint(115 + (4 * Math.Cos(radians)), 100 - (4 * Math.Sin(radians)));
        _ground = new Vector3(115, 0, 100);

        cursor.Frame(Cursor, Camera);

        var announcement = cursor.Shown?.Announcement;
        Assert.Equal(MagnetTarget.PlanSpan, cursor.Resolved?.Target);
        Assert.Equal(MagnetJoin.TJunction, announcement?.Join);
        Assert.Equal(
            MagnetAnnouncement.Of(cursor.Resolved!.Value, _roads, null, JoinRules, _marks!.Ghost?.WithTheClick), announcement);
    }

    // CA-H045-1: the click takes the resolved point of that instant.
    [Fact]
    public void ResolveAt_NearTheEnd_GivesTheEndOfTheStroke()
    {
        var result = _cursor.ResolveAt(Cursor, NearTheEnd);

        Assert.Equal(MagnetTarget.PlanPoint, result.Target);
        Assert.Equal(new Mm2(30_000, 10_000), result.Point);
    }

    // A cursor that feeds the ghost of a model of the drawing, cut with the rules of the pieces.
    private RoadMagnetCursor CursorWithTheGhost()
    {
        _marks = new PlanMarkModel(_roads, new PieceRules(), InlinePreviewWorker.Instance);
        return new RoadMagnetCursor(new RoadMagnetCursorSetup(
            Parameters, _selector, _roads, () => null, JoinRules, Resolver(), _ => _ground, _screen, _marks));
    }

    private static ActionResolver Resolver() => new(Catalogue(), Bindings(), new HashSet<string>());

    private static readonly string[] ProfileIds =
    [
        "no_tool", "roads_draw", "roads_edit", "roads_path", "roads_footbridge", "terrain_level",
        "terrain_excavate", "terrain_fill", "terrain_sloped_plane", "terrain_terrace", "terrain_wall",
        "ditches_ditch",
    ];

    private static List<InputProfile> Profiles() =>
        [.. ProfileIds.Select(id => new InputProfile(id, id == "roads_draw" ? ["global", "draw"] : ["global"]))];

    private static ActionCatalogue Catalogue() => new(
        [new(RoadMagnetCursor.ToggleAction), new(RoadMagnetCursor.SuspendAction)],
        [new("global", 1), new("draw", 4)],
        Profiles(),
        new HashSet<string> { "KeyI", "AltLeft", "AltRight" });

    private static InputBinding[] Bindings() =>
    [
        new(RoadMagnetCursor.ToggleAction, "draw", "KeyI"),
        new(RoadMagnetCursor.SuspendAction, "draw", "AltLeft", Gesture: InputGesture.Hold),
        new(RoadMagnetCursor.SuspendAction, "draw", "AltRight", Gesture: InputGesture.Hold),
    ];

    // A screen seen from straight above: the pixels are the metres on the ground over the metres a pixel covers.
    private sealed class FlatScreen : IMagnetCursorScreen
    {
        private Vector3 _ground;

        public double MetresPerPixel { get; set; } = NearMPerPx;

        public Dictionary<Mm2, double> AtPoint { get; } = [];

        public double MetresPerPixelAtCursor => MetresPerPixel;

        public void Aim(ScreenPoint cursor, Vector3 ground) => _ground = ground;

        public double MetresPerPixelAt(Mm2 point) => AtPoint.GetValueOrDefault(point, MetresPerPixel);

        public double? PixelsFromCursor(Mm2 point, int? heightTenthMm)
        {
            var (x, z) = ((point.X / 1000.0) - _ground.X, (point.Z / 1000.0) - _ground.Z);
            return Math.Sqrt((x * x) + (z * z)) / MetresPerPixel;
        }
    }
}
