using System;
using System.Linq;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Camera;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>CA-H019b-10c, 10d and 10e: keys, pointer and wheel move the rig of the camera.</summary>
public sealed class CameraControllerTests
{
    private const double MapSizeM = 4000;
    private static readonly CameraViewport View = new(50, 1600, 900);
    private static readonly ScreenPoint Middle = new(800, 450);
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly CameraController _controller;

    public CameraControllerTests()
    {
        var world = new CameraWorld(
            CameraFixtures.Relief(MapSizeM, (_, _) => 0), CameraFixtures.Layout(MapSizeM), new Dry(), MapSizeM, View);
        _controller = new CameraController(CameraFixtures.Initial, ValleyFixtures.Controls, world, new ManualTime());
    }

    private sealed class Dry : IWaterSurfaceView
    {
        public float? CeilingAt(WorldPoint point) => null;

        public float? SurfaceAt(WorldPoint point) => null;
    }

    private CameraState Desired => _controller.Rig.Desired;

    private void Drag(PointerButton button, ScreenPoint from, ScreenPoint to)
    {
        _controller.PointerMoved(from);
        _controller.ButtonChanged(button, from, KeyModifiers.None, down: true);
        _controller.PointerMoved(to);
        _controller.PointerMoved(new ScreenPoint(to.X + 1, to.Y));
    }

    [Fact]
    public void Tick_HeldKey_MovesTheCameraUntilItIsReleased()
    {
        var key = new KeyPress("KeyW", "w");
        _controller.KeyChanged(key, down: true);
        _controller.Tick(Second);
        var moved = Desired.PivotZ;
        _controller.KeyChanged(key, down: false);
        _controller.Tick(Second);

        Assert.True(moved < 2000, "W moves the pivot towards the north (-Z).");
        Assert.Equal(moved, Desired.PivotZ);
    }

    [Fact]
    public void UploadFocus_AfterMovingThePivot_HasTheNewPivotAndABoxAroundIt()
    {
        _controller.Rig.FlyTo(500, 500, reduceMotion: true);
        _controller.Tick(TimeSpan.Zero);

        var focus = _controller.UploadFocus;

        Assert.Equal(new WorldPoint(500, 500), focus.Pivot);
        Assert.True(focus.VisibleMin.X <= 500 && focus.VisibleMax.X >= 500);
        Assert.True(focus.VisibleMin.Z <= 500 && focus.VisibleMax.Z >= 500);
        Assert.True(focus.VisibleMax.X < MapSizeM / 2, "The box follows the camera, not the whole map.");
    }

    [Fact]
    public void UploadFocus_FedToTheScheduler_UploadsFirstWhatIsInViewNearTheNewPivot()
    {
        const int chunksPerSide = 125;
        var scheduler = new UploadScheduler(new UploadLimits(25, 32, 8, 1), new UploadLayout(chunksPerSide, chunksPerSide, 5, 32));
        _controller.Rig.FlyTo(3500, 3500, reduceMotion: true);
        _controller.Tick(TimeSpan.Zero);
        var nearOrigin = (10 * chunksPerSide) + 10;
        var nearPivot = (109 * chunksPerSide) + 109;
        scheduler.MarkDirty(nearOrigin);
        scheduler.MarkDirty(nearPivot);

        var focus = _controller.UploadFocus;
        var batch = scheduler.NextBatch(in focus);

        Assert.Equal([nearPivot, nearOrigin], batch.ToArray());
    }

    [Fact]
    public void Tick_GivesTheSnapshotOfTheRigAsItStandsThen()
    {
        _controller.KeyChanged(new KeyPress("KeyW", "w"), down: true);
        _controller.Tick(Second);

        Assert.Equal(_controller.Rig.Effective, _controller.Effective);
        Assert.Equal(CameraClipping.For(CameraFixtures.Initial, _controller.Rig.Effective.DistanceM), _controller.Clip);
        Assert.Equal(_controller.Rig.Effective.PivotZ, _controller.Effective.PivotZ);
    }

    [Fact]
    public void RigChangedBetweenTicks_ShowsInTheNextSnapshotNotInTheCurrentOne()
    {
        _controller.Tick(Second);
        var seen = _controller.Effective;
        var position = _controller.Projection.Position;

        _controller.Rig.FlyTo(500, 500, reduceMotion: true);
        _controller.Resize(800, 450);

        Assert.Equal(seen, _controller.Effective);
        Assert.Equal(position, _controller.Projection.Position);

        _controller.Tick(Second);

        Assert.NotEqual(seen, _controller.Effective);
        Assert.NotEqual(position, _controller.Projection.Position);
    }

    [Fact]
    public void KeyChanged_WithATextFieldFocused_DoesNotMoveTheCamera()
    {
        _controller.KeyChanged(new KeyPress("KeyW", "w"), down: true, textFieldFocused: true);
        _controller.Tick(Second);

        Assert.Equal(2000, Desired.PivotZ);
    }

    [Fact]
    public void KeyChanged_ZoomKeyWithATextFieldFocused_DoesNotZoom()
    {
        var before = _controller.Effective.DistanceM;

        _controller.KeyChanged(new KeyPress("Equal", "="), down: true, textFieldFocused: true);
        _controller.Tick(TimeSpan.FromMilliseconds(16));

        Assert.Equal(before, _controller.Effective.DistanceM);
    }

    [Fact]
    public void KeyChanged_ReleaseWithATextFieldFocused_StopsTheHeldKey()
    {
        var key = new KeyPress("KeyW", "w");
        _controller.KeyChanged(key, down: true);
        _controller.KeyChanged(key, down: false, textFieldFocused: true);
        _controller.Tick(Second);

        Assert.Equal(2000, Desired.PivotZ);
    }

    [Fact]
    public void LoseFocus_StopsTheHeldKeys()
    {
        _controller.KeyChanged(new KeyPress("KeyW", "w"), down: true);

        _controller.LoseFocus();
        _controller.Tick(Second);

        Assert.Equal(2000, Desired.PivotZ);
    }

    // Camera and controls, rules 15 and 20 (story tools 088d3b4): on AZERTY, Z is on the key that pans forward.
    [Theory]
    [InlineData("terrain_excavate", "z", false)]
    [InlineData("terrain_excavate", "w", true)]
    [InlineData("no_tool", "z", true)]
    public void KeyChanged_MovementKeyWithModifiers_MovesUnlessTheActiveProfileClaimsIt(string profileId, string letter, bool moves)
    {
        var profile = ValleyFixtures.Controls.Catalogue.Profiles.Single(candidate => candidate.Id == profileId);

        _controller.KeyChanged(
            new KeyPress("KeyW", letter, KeyModifiers.Ctrl | KeyModifiers.Shift), down: true, activeProfile: profile);
        _controller.Tick(Second);

        Assert.Equal(moves, Desired.PivotZ < 2000);
    }

    private static CameraController WithEdgeScroll()
    {
        var world = new CameraWorld(
            CameraFixtures.Relief(MapSizeM, (_, _) => 0), CameraFixtures.Layout(MapSizeM), new Dry(), MapSizeM, View);
        return new CameraController(
            CameraFixtures.Initial with { EdgeScroll = true }, ValleyFixtures.Controls, world, new ManualTime());
    }

    [Fact]
    public void LoseFocus_WithTheCursorAtTheEdge_StopsTheEdgeScroll()
    {
        var controller = WithEdgeScroll();
        controller.PointerMoved(new ScreenPoint(0, 450));
        controller.LoseFocus();

        controller.Tick(Second);

        Assert.Equal(2000, controller.Rig.Desired.PivotX);
    }

    [Fact]
    public void PointerLeft_WithTheCursorAtTheEdge_StopsTheEdgeScroll()
    {
        var controller = WithEdgeScroll();
        controller.PointerMoved(new ScreenPoint(0, 450));
        controller.PointerLeft();

        controller.Tick(Second);

        Assert.Equal(2000, controller.Rig.Desired.PivotX);
    }

    [Fact]
    public void Tick_WithTheCursorAtTheEdge_StillScrolls()
    {
        var controller = WithEdgeScroll();
        controller.PointerMoved(new ScreenPoint(0, 450));

        controller.Tick(Second);

        Assert.NotEqual(2000, controller.Rig.Desired.PivotX);
    }

    [Fact]
    public void Tick_ZoomKey_ComesCloser()
    {
        var before = _controller.Effective.DistanceM;

        _controller.KeyChanged(new KeyPress("Equal", "="), down: true);
        _controller.Tick(TimeSpan.FromMilliseconds(16));

        Assert.True(_controller.Effective.DistanceM < before);
    }

    [Fact]
    public void Wheel_OverTheGround_ComesCloser()
    {
        var before = _controller.Effective.DistanceM;
        _controller.PointerMoved(Middle);

        _controller.Wheel(1, KeyModifiers.None);
        _controller.Tick(TimeSpan.Zero);

        Assert.True(_controller.Effective.DistanceM < before);
    }

    [Theory]
    [InlineData(2, 2, 102, 102)]
    [InlineData(1598, 2, 1498, 102)]
    [InlineData(2, 898, 102, 798)]
    [InlineData(1598, 898, 1498, 798)]
    [InlineData(800, 450, 700, 400)]
    public void RightDrag_FromTheCentreAndFromEachCorner_PansTheGround(float fromX, float fromY, float toX, float toY)
    {
        Drag(PointerButton.Right, new ScreenPoint(fromX, fromY), new ScreenPoint(toX, toY));

        var moved = Math.Abs(Desired.PivotX - 2000) + Math.Abs(Desired.PivotZ - 2000);
        Assert.True(moved > 1, $"The pivot moved {moved} m.");
    }

    [Fact]
    public void RightDrag_StartedOverTheInterface_IsNotOfTheCamera()
    {
        _controller.PointerMoved(Middle);
        _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: true, overInterface: true);
        _controller.PointerMoved(new ScreenPoint(700, 400));
        _controller.PointerMoved(new ScreenPoint(701, 400));

        Assert.Equal(new CameraState(2000, 2000, 150, 0, 45), Desired);
    }

    // CA-H081b-2: the right click that was not a drag is "back"; the one that was a drag only moves the camera.
    [Fact]
    public void RightClick_WithoutADrag_TellsOnce()
    {
        var told = 0;
        _controller.BackClicked += () => told++;

        _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: true);
        _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: false);

        Assert.Equal(1, told);
    }

    [Fact]
    public void RightClick_TwiceInARow_TellsTwice()
    {
        var told = 0;
        _controller.BackClicked += () => told++;

        for (var click = 0; click < 2; click++)
        {
            _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: true);
            _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: false);
        }

        Assert.Equal(2, told);
    }

    // Previa r646 m-1: the click that goes back is the one data/ binds to "back", not a button fixed in the code.
    [Fact]
    public void BackBoundToTheMiddleButton_TheMiddleClickTellsAndTheRightOneDoesNot()
    {
        var controls = ValleyFixtures.Controls with
        {
            Bindings = [.. ValleyFixtures.Controls.Bindings.Select(binding =>
                binding is { Action: "back", Input: "mouse_right" } ? binding with { Input = "mouse_middle" } : binding)],
        };
        var world = new CameraWorld(
            CameraFixtures.Relief(MapSizeM, (_, _) => 0), CameraFixtures.Layout(MapSizeM), new Dry(), MapSizeM, View);
        var controller = new CameraController(CameraFixtures.Initial, controls, world, new ManualTime());
        var told = new System.Collections.Generic.List<PointerButton>();
        var clicking = PointerButton.Left;
        controller.BackClicked += () => told.Add(clicking);

        foreach (var button in new[] { PointerButton.Right, PointerButton.Middle })
        {
            clicking = button;
            controller.ButtonChanged(button, Middle, KeyModifiers.None, down: true);
            controller.ButtonChanged(button, Middle, KeyModifiers.None, down: false);
        }

        Assert.Equal([PointerButton.Middle], told);
    }

    [Fact]
    public void RightDrag_DoesNotTell()
    {
        var told = 0;
        _controller.BackClicked += () => told++;
        var to = new ScreenPoint(700, 400);

        Drag(PointerButton.Right, Middle, to);
        _controller.ButtonChanged(PointerButton.Right, to, KeyModifiers.None, down: false);

        Assert.Equal(0, told);
    }

    [Fact]
    public void RightClick_OverTheInterface_OrLeftClick_DoesNotTell()
    {
        var told = 0;
        _controller.BackClicked += () => told++;

        _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: true, overInterface: true);
        _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: false);
        _controller.ButtonChanged(PointerButton.Left, Middle, KeyModifiers.None, down: true);
        _controller.ButtonChanged(PointerButton.Left, Middle, KeyModifiers.None, down: false);

        Assert.Equal(0, told);
    }

    [Fact]
    public void LeftDrag_IsNotOfTheCamera()
    {
        Drag(PointerButton.Left, Middle, new ScreenPoint(700, 400));

        Assert.Equal(new CameraState(2000, 2000, 150, 0, 45), Desired);
    }

    [Fact]
    public void MiddleDrag_OrbitsAroundThePointUnderTheCursorAndLetsGo()
    {
        Drag(PointerButton.Middle, Middle, new ScreenPoint(900, 450));

        Assert.NotNull(_controller.OrbitPoint);
        Assert.NotEqual(0, Desired.YawDeg);

        _controller.ButtonChanged(PointerButton.Middle, new ScreenPoint(901, 450), KeyModifiers.None, down: false);

        Assert.Null(_controller.OrbitPoint);
    }

    [Fact]
    public void LoseFocus_InTheMiddleOfADrag_LetsGoOfThePoint()
    {
        Drag(PointerButton.Middle, Middle, new ScreenPoint(900, 450));

        _controller.LoseFocus();

        Assert.Null(_controller.OrbitPoint);
    }

    // CA-H018b2c-5 (previa r747): a dialog that opens takes the mouse from the drag that was going on.
    [Theory]
    [InlineData(PointerButton.Middle)]
    [InlineData(PointerButton.Right)]
    public void CancelGesture_InTheMiddleOfADrag_TheCameraNoLongerFollowsThePointer(PointerButton button)
    {
        Drag(button, Middle, new ScreenPoint(900, 450));
        var left = Desired;

        _controller.CancelGesture();
        _controller.PointerMoved(new ScreenPoint(1100, 600));

        Assert.Equal(left, Desired);
        Assert.Null(_controller.OrbitPoint);
    }

    [Theory]
    [InlineData(PointerButton.Middle)]
    [InlineData(PointerButton.Right)]
    public void CancelGesture_WithAButtonDownThatHasNotMoved_NoDragStartsLater(PointerButton button)
    {
        _controller.ButtonChanged(button, Middle, KeyModifiers.None, down: true);
        var left = Desired;

        _controller.CancelGesture();
        _controller.PointerMoved(new ScreenPoint(1100, 600));
        _controller.PointerMoved(new ScreenPoint(1101, 600));

        Assert.Equal(left, Desired);
    }

    [Fact]
    public void CancelGesture_AfterTheRelease_TheNextPressDragsAgain()
    {
        Drag(PointerButton.Middle, Middle, new ScreenPoint(900, 450));
        _controller.CancelGesture();
        _controller.ButtonChanged(PointerButton.Middle, Middle, KeyModifiers.None, down: false);
        var left = Desired;

        Drag(PointerButton.Middle, Middle, new ScreenPoint(900, 450));

        Assert.NotEqual(left, Desired);
    }

    // Story tools 085 (previa r986): a request to take the view somewhere is ignored while a drag lasts.
    [Theory]
    [InlineData(PointerButton.Middle)]
    [InlineData(PointerButton.Right)]
    public void FlyTo_InTheMiddleOfADrag_IsIgnoredAlsoAfterTheRelease(PointerButton button)
    {
        var to = new ScreenPoint(900, 450);
        Drag(button, Middle, to);
        var left = Desired;

        _controller.FlyTo(500, 500, reduceMotion: true);

        Assert.Equal(left, Desired);

        _controller.ButtonChanged(button, new ScreenPoint(to.X + 1, to.Y), KeyModifiers.None, down: false);
        _controller.Tick(Second);

        Assert.Equal(left.PivotX, Desired.PivotX);
        Assert.Equal(left.PivotZ, Desired.PivotZ);
    }

    [Theory]
    [InlineData(PointerButton.Middle)]
    [InlineData(PointerButton.Right)]
    public void FlyTo_AfterADragIsReleased_Flies(PointerButton button)
    {
        Drag(button, Middle, new ScreenPoint(900, 450));
        _controller.ButtonChanged(button, new ScreenPoint(901, 450), KeyModifiers.None, down: false);

        _controller.FlyTo(500, 500, reduceMotion: true);

        Assert.Equal(500, Desired.PivotX);
        Assert.Equal(500, Desired.PivotZ);
    }

    // A button held that has not moved is not a drag yet.
    [Fact]
    public void FlyTo_WithAButtonDownThatHasNotMoved_Flies()
    {
        _controller.ButtonChanged(PointerButton.Right, Middle, KeyModifiers.None, down: true);

        _controller.FlyTo(500, 500, reduceMotion: true);

        Assert.Equal(500, Desired.PivotX);
    }

    [Fact]
    public void EffectiveAndClip_ComeFromTheRigAndTheClippingOfItsDistance()
    {
        Assert.Equal(_controller.Rig.Effective, _controller.Effective);
        Assert.Equal(CameraClipping.For(CameraFixtures.Initial, _controller.Rig.Effective.DistanceM), _controller.Clip);
    }

    [Fact]
    public void Resize_ToNothing_FreezesTheCamera()
    {
        _controller.Resize(0, 0);
        _controller.KeyChanged(new KeyPress("KeyW", "w"), down: true);

        _controller.Tick(Second);

        Assert.Equal(2000, Desired.PivotZ);
    }
}
