using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>Drag, orbit and zoom towards the cursor (camara-y-controles, rules 2, 3 and 4 and edge cases).</summary>
public class CameraGesturesTests
{
    private const double MapSizeM = 4000;
    private const double Wide = 16.0 / 9;

    private static readonly CameraViewport View = new(50, 1600, 900);
    private static readonly CameraState Centre = new(2000, 2000, 100, 0, 45);
    private static readonly ScreenPoint Middle = new(800, 450);
    private static readonly ScreenPoint Sky = new(800, 5);

    private sealed class Scene
    {
        private readonly TerrainHeightSampler _ground;

        public Scene(CameraState initial, Func<double, double, double>? heightM = null, IWaterSurfaceView? water = null)
        {
            _ground = CameraFixtures.Relief(MapSizeM, heightM ?? ((_, _) => 0));
            var surface = water ?? new DryGround();
            var limits = new CameraConstraints(CameraFixtures.Initial, _ground, surface, MapSizeM);
            Rig = new CameraRig(CameraFixtures.Initial, limits, Wide, initial);
            Picker = new TerrainPicker(_ground, CameraFixtures.Layout(MapSizeM), 2);
            Gestures = new CameraGestures(CameraFixtures.Initial, Rig, Picker, surface);
        }

        public CameraRig Rig { get; }

        public TerrainPicker Picker { get; }

        public CameraGestures Gestures { get; }

        public CameraProjection Projection => new(
            Rig.Effective,
            Rig.PivotHeightM,
            View,
            CameraClipping.For(CameraFixtures.Initial, Rig.Effective.DistanceM));

        public Vector3 Under(ScreenPoint cursor) =>
            Picker.PointUnder(Projection.RayThrough(new Vector2(cursor.X, cursor.Y)), 20_000)!.Value;

        public void Drag(PointerButton button, ScreenPoint from, params ScreenPoint[] path)
        {
            var kind = GestureKind.DragStart;
            foreach (var point in path)
            {
                Gestures.Handle(new GestureEvent(kind, button, from, point), View);
                Rig.Update(CameraMoves.None, 0, TimeSpan.FromSeconds(1.0 / 60));
                kind = GestureKind.DragMove;
            }

            Gestures.Handle(new GestureEvent(GestureKind.DragEnd, button, from, path[^1]), View);
        }

        public void AssertUnder(Vector3 point, ScreenPoint cursor)
        {
            var seen = Projection.Project(point)!.Value;

            Assert.Equal(cursor.X, seen.X, 1.0);
            Assert.Equal(cursor.Y, seen.Y, 1.0);
        }
    }

    private static double Slope(double x, double z) => Math.Max(0, 2100 - z) * 0.3;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ca03_RightDrag_KeepsTheGrabbedPointUnderTheCursor(bool sloping)
    {
        var scene = new Scene(Centre, sloping ? Slope : null);
        var from = new ScreenPoint(700, 500);
        var grabbed = scene.Under(from);

        scene.Drag(PointerButton.Right, from, new(760, 460), new(850, 420), new(900, 500));

        scene.AssertUnder(grabbed, new ScreenPoint(900, 500));
        Assert.NotEqual(Centre.PivotX, scene.Rig.Desired.PivotX);
    }

    [Fact]
    public void Ca03_RightDrag_OverWater_GrabsTheSurface()
    {
        var scene = new Scene(Centre, water: new FakeWater(_ => 10));
        var from = new ScreenPoint(700, 500);
        var onGround = scene.Projection.RayThrough(new Vector2(from.X, from.Y));
        var alongM = (10 - onGround.Origin.Y) / onGround.Direction.Y;
        var grabbed = onGround.Origin + (onGround.Direction * alongM);

        scene.Drag(PointerButton.Right, from, new ScreenPoint(900, 500));

        scene.AssertUnder(grabbed, new ScreenPoint(900, 500));
    }

    // Water that rises in a neighbouring chunk (a ceiling) but is not under the cursor: the picked point is the ground.
    private static FakeWater WaterOnlyNextDoor() => new(_ => 10, _ => null);

    [Fact]
    public void CaH038b2_RightDrag_WithHigherWaterNextDoor_GrabsTheGround()
    {
        var scene = new Scene(Centre, water: WaterOnlyNextDoor());
        var from = new ScreenPoint(700, 500);
        var grabbed = scene.Under(from);

        scene.Drag(PointerButton.Right, from, new ScreenPoint(900, 500));

        scene.AssertUnder(grabbed, new ScreenPoint(900, 500));
    }

    [Fact]
    public void CaH038b2_OrbitMark_WithHigherWaterNextDoor_IsOnTheGround()
    {
        var scene = new Scene(Centre, water: WaterOnlyNextDoor());
        var from = new ScreenPoint(700, 500);
        var ground = scene.Under(from);

        scene.Gestures.Handle(new GestureEvent(GestureKind.DragStart, PointerButton.Middle, from, from), View);

        Assert.Equal(ground.Y, scene.Gestures.OrbitPoint!.Value.Y, 0.01);
    }

    [Fact]
    public void Ca03b_RightDragFromTheSky_DoesNotPan()
    {
        var scene = new Scene(Centre with { PitchDeg = 5 });

        scene.Drag(PointerButton.Right, Sky, new ScreenPoint(1000, 800));

        Assert.Equal(Centre.PivotX, scene.Rig.Desired.PivotX);
        Assert.Equal(Centre.PivotZ, scene.Rig.Desired.PivotZ);
    }

    [Fact]
    public void Ca03b_CursorAboveTheHorizon_StopsThePivot()
    {
        var scene = new Scene(Centre with { PitchDeg = 10 });
        var from = new ScreenPoint(800, 700);
        var below = new ScreenPoint(800, 650);
        scene.Gestures.Handle(new GestureEvent(GestureKind.DragStart, PointerButton.Right, from, below), View);
        var there = scene.Rig.Desired;

        scene.Gestures.Handle(new GestureEvent(GestureKind.DragMove, PointerButton.Right, from, Sky), View);

        Assert.NotEqual(Centre.PivotZ, there.PivotZ);
        Assert.Equal(there, scene.Rig.Desired);
    }

    [Theory]
    [InlineData(false, 8, false)]
    [InlineData(true, 8, true)]
    [InlineData(true, 9, false)]
    public void Ca05_EdgeScroll_OnlyWhenEnabledAndWithinTheMargin(bool enabled, float fromEdgePx, bool moves)
    {
        var scene = new Scene(Centre);
        scene.Gestures.EdgeScrollEnabled = enabled;

        var left = scene.Gestures.EdgeMoves(new ScreenPoint(fromEdgePx, 450), View);
        var right = scene.Gestures.EdgeMoves(new ScreenPoint(View.WidthPx - fromEdgePx, 450), View);
        var top = scene.Gestures.EdgeMoves(new ScreenPoint(800, fromEdgePx), View);
        var bottom = scene.Gestures.EdgeMoves(new ScreenPoint(800, View.HeightPx - fromEdgePx), View);

        Assert.Equal(moves ? CameraMoves.Left : CameraMoves.None, left);
        Assert.Equal(moves ? CameraMoves.Right : CameraMoves.None, right);
        Assert.Equal(moves ? CameraMoves.Forward : CameraMoves.None, top);
        Assert.Equal(moves ? CameraMoves.Back : CameraMoves.None, bottom);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ca06_MiddleDrag_OrbitsRigidlyAroundThePointUnderIt(bool sloping)
    {
        var scene = new Scene(Centre, sloping ? Slope : null);
        var from = new ScreenPoint(600, 600);
        var point = scene.Under(from);

        scene.Drag(PointerButton.Middle, from, new(650, 600), new(700, 600));

        Assert.Equal(25, scene.Rig.Desired.YawDeg, 0.001);
        scene.AssertUnder(point, from);
        var centre = scene.Under(Middle);
        Assert.Equal(centre.X, scene.Rig.Desired.PivotX, 0.1);
        Assert.Equal(centre.Z, scene.Rig.Desired.PivotZ, 0.1);
    }

    [Fact]
    public void Ca06_MiddleDragThatHasNotMovedYet_LeavesTheImageAlone()
    {
        var scene = new Scene(Centre, Slope);
        var from = new ScreenPoint(600, 600);
        var point = scene.Under(from);
        var before = scene.Projection.Position;

        scene.Gestures.Handle(new GestureEvent(GestureKind.DragStart, PointerButton.Middle, from, from), View);

        Assert.True(Vector3.Distance(before, scene.Projection.Position) < 0.05f);
        scene.AssertUnder(point, from);
    }

    [Fact]
    public void Ca06_VerticalMiddleDrag_TiltsAroundThePoint()
    {
        var scene = new Scene(Centre);
        var from = new ScreenPoint(600, 600);
        var point = scene.Under(from);

        scene.Drag(PointerButton.Middle, from, new ScreenPoint(600, 640));

        Assert.Equal(55, scene.Rig.Desired.PitchDeg, 0.001);
        scene.AssertUnder(point, from);
    }

    [Fact]
    public void Ca06b_MiddleDragFromTheSky_OrbitsAroundThePivot()
    {
        var scene = new Scene(Centre with { PitchDeg = 5 });

        scene.Drag(PointerButton.Middle, Sky, new ScreenPoint(Sky.X + 100, Sky.Y));

        Assert.Equal(Centre with { PitchDeg = 5, YawDeg = 25 }, scene.Rig.Desired);
    }

    [Theory]
    [InlineData(1, 80)]
    [InlineData(-1, 125)]
    public void Ca08_Wheel_ZoomsTowardsThePointUnderTheCursor(double steps, double distanceM)
    {
        var scene = new Scene(Centre);
        var cursor = new ScreenPoint(1100, 600);
        var point = scene.Under(cursor);

        scene.Gestures.Wheel(steps, cursor, View);

        Assert.Equal(distanceM, scene.Rig.Desired.DistanceM, 0.01);
        scene.AssertUnder(point, cursor);
    }

    [Fact]
    public void Ca08b_WheelOverASlope_KeepsThePointUnderTheCursor()
    {
        var scene = new Scene(Centre, Slope);
        var cursor = new ScreenPoint(900, 250);
        var point = scene.Under(cursor);

        scene.Gestures.Wheel(1, cursor, View);

        Assert.InRange(scene.Rig.Desired.DistanceM, 75, 85);
        scene.AssertUnder(point, cursor);
    }

    // Same ceiling in both scenes, so the rig's limits agree: only the surface under the cursor tells them apart.
    private static CameraState WheelOver(FakeWater water)
    {
        var scene = new Scene(Centre, water: water);

        scene.Gestures.Wheel(1, new ScreenPoint(1100, 600), View);

        return scene.Rig.Desired;
    }

    [Fact]
    public void CaH038b2_Wheel_WithHigherWaterNextDoor_ZoomsTowardsTheGroundNotTheSurface()
    {
        var withoutSurface = WheelOver(WaterOnlyNextDoor());
        var withSurface = WheelOver(new FakeWater(_ => 10, _ => 10));

        Assert.NotEqual(withSurface, withoutSurface);
    }

    [Fact]
    public void Ca08c_Wheel_MovesThePivotTowardsThePoint()
    {
        var scene = new Scene(Centre);
        var cursor = new ScreenPoint(1100, 600);
        var point = scene.Under(cursor);

        scene.Gestures.Wheel(1, cursor, View);

        var now = scene.Rig.Desired;
        Assert.Equal(point.X + (0.8 * (Centre.PivotX - point.X)), now.PivotX, 0.01);
        Assert.Equal(point.Z + (0.8 * (Centre.PivotZ - point.Z)), now.PivotZ, 0.01);
        Assert.Equal((Centre.YawDeg, Centre.PitchDeg), (now.YawDeg, now.PitchDeg));
    }

    [Fact]
    public void Ca08_WheelOverTheSky_ZoomsTowardsThePivot()
    {
        var scene = new Scene(Centre with { PitchDeg = 5 });

        scene.Gestures.Wheel(1, Sky, View);

        Assert.Equal(Centre with { PitchDeg = 5, DistanceM = 80 }, scene.Rig.Desired);
    }

    [Fact]
    public void Ca41c_AtTheEdgeOfTheMap_TheViewTurnsOutwardsAndNothingIsUnderTheCursorThere()
    {
        var scene = new Scene(Centre with { PivotZ = 0 });

        scene.Drag(PointerButton.Middle, Sky, new ScreenPoint(Sky.X + 100, Sky.Y));

        Assert.Equal(25, scene.Rig.Desired.YawDeg, 0.001);
        Assert.Null(scene.Picker.PointUnder(scene.Projection.RayThrough(new Vector2(800, 200)), 20_000));
    }

    // A drag stops a flight, as any other move of the player (CA-17).
    [Theory]
    [InlineData(PointerButton.Right)]
    [InlineData(PointerButton.Middle)]
    public void Ca17_StartingADrag_StopsTheFlight(PointerButton button)
    {
        var scene = new Scene(Centre);
        scene.Rig.FlyTo(3000, 2000, reduceMotion: false);

        scene.Gestures.Handle(new GestureEvent(GestureKind.DragStart, button, Middle, Middle), View);

        Assert.False(scene.Rig.Flying);
    }

    [Theory]
    [InlineData(PointerButton.Right)]
    [InlineData(PointerButton.Middle)]
    public void Ca17_MovingADragDuringAFlight_StopsIt(PointerButton button)
    {
        var scene = new Scene(Centre);
        var drag = new GestureEvent(GestureKind.DragStart, button, Middle, Middle);
        scene.Gestures.Handle(drag, View);
        scene.Rig.FlyTo(3000, 2000, reduceMotion: false);

        scene.Gestures.Handle(drag with { Kind = GestureKind.DragMove, Position = new ScreenPoint(820, 470) }, View);

        Assert.False(scene.Rig.Flying);
    }

    [Fact]
    public void Ca17_WheelOverTheGroundDuringAFlight_StopsIt()
    {
        var scene = new Scene(Centre);
        scene.Rig.FlyTo(3000, 2000, reduceMotion: false);

        scene.Gestures.Wheel(1, Middle, View);

        Assert.False(scene.Rig.Flying);
    }

    // A minimised window has no view: the camera and its queries freeze (edge cases).
    [Theory]
    [InlineData(PointerButton.Right)]
    [InlineData(PointerButton.Middle)]
    public void MinimisedWindow_GesturesLeaveTheCameraAlone(PointerButton button)
    {
        var scene = new Scene(Centre);
        var minimised = new CameraViewport(50, 0, 0);
        var from = new ScreenPoint(600, 600);

        scene.Gestures.Handle(new GestureEvent(GestureKind.DragStart, button, from, Middle), minimised);
        scene.Gestures.Wheel(1, from, minimised);

        Assert.Equal(Centre, scene.Rig.Desired);
    }

    [Fact]
    public void Gestures_AllocateNothingPerFrame()
    {
        var scene = new Scene(Centre);
        var from = new ScreenPoint(600, 600);
        var move = new GestureEvent(GestureKind.DragMove, PointerButton.Middle, from, new ScreenPoint(601, 600));
        scene.Gestures.Handle(move with { Kind = GestureKind.DragStart }, View);
        scene.Gestures.Handle(move, View);

        var before = GC.GetAllocatedBytesForCurrentThread();
        scene.Gestures.Handle(move with { Position = new ScreenPoint(610, 605) }, View);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
