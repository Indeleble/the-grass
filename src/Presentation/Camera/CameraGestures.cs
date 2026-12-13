using System;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>
/// The mouse over the world (camara-y-controles, rules 2, 3 and 4): dragging the ground, orbiting and zooming towards
/// the point under the cursor, and the screen edges. It only changes what the player asks for; the limits of the rig
/// come afterwards and win over keeping a point under the cursor (rule 5). It allocates nothing.
/// </summary>
public sealed class CameraGestures
{
    private const double ZenithDeg = 90;

    private readonly CameraSettings _settings;
    private readonly CameraRig _rig;
    private readonly TerrainPicker _picker;
    private readonly IWaterSurfaceView _water;

    private Vector3? _grabbed;
    private ScreenPoint _orbitCursor;

    public CameraGestures(CameraSettings settings, CameraRig rig, TerrainPicker picker, IWaterSurfaceView water)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(water);

        _settings = settings;
        _rig = rig;
        _picker = picker;
        _water = water;
        EdgeScrollEnabled = settings.EdgeScroll;
    }

    /// <summary>The option of the player to pan with the cursor at the edge of the screen.</summary>
    public bool EdgeScrollEnabled { get; set; }

    /// <summary>The point the current orbit turns around, where its mark is drawn; null around the pivot.</summary>
    public Vector3? OrbitPoint { get; private set; }

    /// <summary>The right button drags the ground and the middle one orbits; other gestures are not of the camera.</summary>
    public void Handle(GestureEvent gesture, CameraViewport viewport)
    {
        if (gesture.Button == PointerButton.Left)
        {
            return;
        }

        // A minimised window has no view: nothing moves, but the drag still ends.
        if (Minimised(viewport) && gesture.Kind is not (GestureKind.DragEnd or GestureKind.Cancelled))
        {
            return;
        }

        switch (gesture.Kind)
        {
            case GestureKind.DragStart:
                Start(gesture, viewport);
                Move(gesture, viewport);
                break;
            case GestureKind.DragMove:
                Move(gesture, viewport);
                break;
            case GestureKind.DragEnd:
                if (!Minimised(viewport))
                {
                    Move(gesture, viewport);
                }

                Release();
                break;
            case GestureKind.Cancelled:
                Release();
                break;
        }
    }

    /// <summary>Zooms by some steps towards the point under the cursor, or towards the pivot without one.</summary>
    public void Wheel(double steps, ScreenPoint cursor, CameraViewport viewport)
    {
        if (steps == 0 || Minimised(viewport))
        {
            return;
        }

        _rig.StopFlight();

        var seen = _rig.Effective;
        var view = ProjectionOf(seen, viewport);
        if (PointUnder(view, cursor) is not { } point)
        {
            _rig.Update(CameraMoves.None, steps, TimeSpan.Zero);
            return;
        }

        var zoomedM = Math.Clamp(
            CameraFormulas.ZoomedDistanceM(seen.DistanceM, _settings.ZoomFactor, steps),
            _settings.MinDistanceM,
            _rig.MaxDistanceM());
        var camera = Vector3.Lerp(point, view.Position, (float)(zoomedM / seen.DistanceM));
        AimFrom(camera, seen with { DistanceM = zoomedM }, _rig.Desired.PitchDeg, viewport);
    }

    /// <returns>The moves of a cursor at the edge of the screen, to add to those of the keyboard.</returns>
    public CameraMoves EdgeMoves(ScreenPoint cursor, CameraViewport viewport)
    {
        if (!EdgeScrollEnabled)
        {
            return CameraMoves.None;
        }

        var margin = _settings.EdgeMarginPx;
        var aside = cursor.X <= margin ? CameraMoves.Left
            : cursor.X >= viewport.WidthPx - margin ? CameraMoves.Right
            : CameraMoves.None;
        var ahead = cursor.Y <= margin ? CameraMoves.Forward
            : cursor.Y >= viewport.HeightPx - margin ? CameraMoves.Back
            : CameraMoves.None;

        return aside | ahead;
    }

    private void Start(GestureEvent gesture, CameraViewport viewport)
    {
        Release();
        _rig.StopFlight();
        var point = PointUnder(ProjectionOf(_rig.Effective, viewport), gesture.Origin);
        if (gesture.Button == PointerButton.Right)
        {
            _grabbed = point;
            _rig.HoldPivotHeight = point is not null;
        }
        else
        {
            OrbitPoint = point;
            _orbitCursor = gesture.Origin;
        }
    }

    private void Move(GestureEvent gesture, CameraViewport viewport)
    {
        if (gesture.Button == PointerButton.Right)
        {
            Pan(gesture.Position, viewport);
        }
        else
        {
            Orbit(gesture.Position, viewport);
        }
    }

    private void Release()
    {
        _grabbed = null;
        OrbitPoint = null;
        _rig.HoldPivotHeight = false;
    }

    // Over the horizontal plane of the grabbed point; above its horizon, or grazing it, the pivot waits.
    private void Pan(ScreenPoint cursor, CameraViewport viewport)
    {
        if (_grabbed is not { } grabbed)
        {
            return;
        }

        var ray = RayOf(ProjectionOf(_rig.Effective, viewport), cursor);
        if (ray.Direction.Y > -Math.Sin(CameraFormulas.Radians(_settings.MinGrazingAngleDeg)))
        {
            return;
        }

        if (MeetsHeight(ray, grabbed.Y) is { } now)
        {
            _rig.StopFlight();
            var desired = _rig.Desired;
            _rig.MovePivot(desired.PivotX + grabbed.X - now.X, desired.PivotZ + grabbed.Z - now.Z);
        }
    }

    private void Orbit(ScreenPoint cursor, CameraViewport viewport)
    {
        double acrossPx = cursor.X - _orbitCursor.X;
        double downPx = cursor.Y - _orbitCursor.Y;
        _orbitCursor = cursor;
        if (acrossPx == 0 && downPx == 0)
        {
            return;
        }

        _rig.StopFlight();
        var (seen, desired) = (_rig.Effective, _rig.Desired);
        var yawDeg = seen.YawDeg + (acrossPx * _settings.OrbitSensitivityDegPerPx);
        var pitchDeg = Tilted(desired.PitchDeg, seen.PitchDeg, downPx * _settings.OrbitSensitivityDegPerPx);
        if (OrbitPoint is not { } point)
        {
            _rig.MoveTo(desired with { YawDeg = yawDeg, PitchDeg = pitchDeg });
            return;
        }

        // While a limit holds the view up, asking for less does not turn the camera.
        var seenPitchDeg = seen.PitchDeg > desired.PitchDeg ? Math.Max(pitchDeg, seen.PitchDeg) : pitchDeg;
        var turned = seen with { YawDeg = yawDeg, PitchDeg = seenPitchDeg };

        // The rigid turn: the point keeps its place as seen by the camera, so it stays under the same pixel.
        var local = Vector3.Transform(point, ProjectionOf(seen, viewport).View);
        var offset = Vector3.TransformNormal(local, Matrix4x4.Transpose(ProjectionOf(turned, viewport).View));
        AimFrom(point - offset, turned, pitchDeg, viewport);
    }

    // Away from a limit it starts from what is seen, so there is no dead zone; towards it, from what was asked.
    private double Tilted(double desiredDeg, double seenDeg, double tiltDeg)
    {
        if (tiltDeg == 0)
        {
            return desiredDeg;
        }

        var fromDeg = tiltDeg > 0 ? Math.Max(desiredDeg, seenDeg) : desiredDeg;
        return Math.Clamp(fromDeg + tiltDeg, _settings.MinPitchDeg, ZenithDeg);
    }

    // The camera stands at a place and looks along the view: the pivot and the distance come from the ground ahead.
    private void AimFrom(Vector3 camera, CameraState view, double desiredPitchDeg, CameraViewport viewport)
    {
        var centre = new Vector2(viewport.WidthPx, viewport.HeightPx) / 2;
        var ray = new CameraRay(camera, ProjectionOf(view, viewport).RayThrough(centre).Direction);
        var pivot = GroundUnder(ray) ?? camera + (ray.Direction * (float)view.DistanceM);

        _rig.Reframe(view with
        {
            PivotX = pivot.X,
            PivotZ = pivot.Z,
            DistanceM = Vector3.Distance(camera, pivot),
            PitchDeg = desiredPitchDeg,
        });
    }

    private static bool Minimised(CameraViewport viewport) => viewport.WidthPx <= 0 || viewport.HeightPx <= 0;

    private CameraProjection ProjectionOf(CameraState state, CameraViewport viewport) =>
        new(state, _rig.PivotHeightM, viewport, CameraClipping.For(_settings, state.DistanceM));

    private static CameraRay RayOf(CameraProjection view, ScreenPoint cursor) =>
        view.RayThrough(new Vector2(cursor.X, cursor.Y));

    private Vector3? PointUnder(CameraProjection view, ScreenPoint cursor) => GroundUnder(RayOf(view, cursor));

    // The visible ground: the terrain or, where there is water over it, its surface (rule 1).
    private Vector3? GroundUnder(CameraRay ray)
    {
        if (_picker.PointUnder(ray, _settings.ViewDistanceM) is not { } ground)
        {
            return null;
        }

        var surface = _water.SurfaceHeightAt(new WorldPoint(ground.X, ground.Z));
        return surface > ground.Y ? MeetsHeight(ray, surface.Value) ?? ground : ground;
    }

    private static Vector3? MeetsHeight(CameraRay ray, float heightM)
    {
        var alongM = (heightM - ray.Origin.Y) / ray.Direction.Y;
        return alongM > 0 && float.IsFinite(alongM) ? ray.Origin + (ray.Direction * alongM) : null;
    }
}
