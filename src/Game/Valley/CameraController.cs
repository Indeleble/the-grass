using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>What the camera stands over: the relief, the water, the size of the map and the size of the view.</summary>
public sealed record CameraWorld(
    TerrainHeightSampler Ground, TerrainHeightLayout Layout, IWaterSurfaceView Water, double MapSizeM, CameraViewport Viewport);

/// <summary>Joins the keys, the pointer and the wheel to the rig of the camera; the nodes of Godot only forward events.</summary>
public sealed class CameraController
{
    private readonly CameraSettings _settings;
    private readonly CameraActions _actions;
    private readonly GestureRecognizer _recognizer;
    private readonly CameraGestures _gestures;
    private CameraViewport _viewport;
    private ScreenPoint? _cursor;
    private double _zoomSteps;
    private CameraState _effective;
    private ClipPlanes _clip;
    private CameraProjection _projection;
    private UploadFocus _uploadFocus;
    private readonly double _mapSizeM;

    public CameraController(CameraSettings settings, ConvertedControls controls, CameraWorld world, IRealTimeSource time)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(world);

        _settings = settings;
        _mapSizeM = world.MapSizeM;
        _viewport = world.Viewport with { FieldOfViewDeg = settings.FieldOfViewDeg };
        _actions = new CameraActions(controls, ToolSelector.NoToolProfileId);
        _recognizer = new GestureRecognizer(controls.Gestures, time, _actions);

        var limits = new CameraConstraints(settings, world.Ground, world.Water, world.MapSizeM);
        var start = CameraRig.NewGame(settings, world.MapSizeM / 2, world.MapSizeM / 2);
        Rig = new CameraRig(settings, limits, AspectOf(_viewport), start);
        var picker = new TerrainPicker(world.Ground, world.Layout, settings.MinGrazingAngleDeg);
        _gestures = new CameraGestures(settings, Rig, picker, world.Water);
        TakeSnapshot();
    }

    /// <summary>The rig, for what the caller asks of the camera by itself: flying to a point, turning to north.</summary>
    public CameraRig Rig { get; }

    /// <summary>
    /// What is seen: what the node copies to the camera of the engine. These three are the snapshot of the last
    /// <see cref="Tick"/>, computed once there: a change of the rig or of the view between two ticks (a flight, a
    /// resize) shows in the next snapshot, not in the current one.
    /// </summary>
    public CameraState Effective => _effective;

    public ClipPlanes Clip => _clip;

    /// <summary>The effective camera of this frame as a value (position and view), for the node to copy to the engine.</summary>
    public CameraProjection Projection => _projection;

    /// <summary>What the render uploads first: the pivot and the box of ground in view, of the last <see cref="Tick"/>.</summary>
    public UploadFocus UploadFocus => _uploadFocus;

    /// <summary>
    /// A click that was not a drag nor over the interface, of the button data/ binds to "back" (the right one by
    /// default): the "back" of the tools (story 081b).
    /// </summary>
    public event Action? BackClicked;

    public double FieldOfViewDeg => _settings.FieldOfViewDeg;

    public int ViewHeightPx => _viewport.HeightPx;

    /// <summary>The point of the ground an orbit turns around, for its mark; null when none is going on.</summary>
    public Vector3? OrbitPoint => _gestures.OrbitPoint;

    /// <summary>The size of the view in logical pixels; a window with no area freezes the camera.</summary>
    public void Resize(int widthPx, int heightPx)
    {
        _viewport = _viewport with { WidthPx = widthPx, HeightPx = heightPx };
        Rig.ViewAspect = AspectOf(_viewport);
    }

    /// <summary>
    /// Takes the view to a point of the map, in metres (rule 7 of the camera). Ignored while a drag lasts: the drag
    /// would bring the grabbed point back under the cursor.
    /// </summary>
    public void FlyTo(double x, double z, bool reduceMotion)
    {
        if (!_recognizer.IsDragging)
        {
            Rig.FlyTo(x, z, reduceMotion);
        }
    }

    /// <summary>A key goes down or up; the engine's repeat events of a key held must not be forwarded (each one would zoom).</summary>
    public void KeyChanged(KeyPress press, bool down, bool textFieldFocused = false, InputProfile? activeProfile = null)
    {
        // A release is always processed so no key stays held; only a press is swallowed by the text field.
        if (down && textFieldFocused)
        {
            return;
        }

        _actions.KeyChanged(press, down, activeProfile);
        if (down)
        {
            _zoomSteps += _actions.ZoomOfPress(press);
        }
    }

    public void ButtonChanged(
        PointerButton button, ScreenPoint point, KeyModifiers modifiers, bool down, bool overInterface = false)
    {
        _cursor = point;
        if (down)
        {
            _recognizer.Press(button, point, modifiers, overInterface);
            return;
        }

        var gesture = _recognizer.Release(button, point);
        _gestures.Handle(gesture, _viewport);
        // Two quick clicks are two steps back, not a double click.
        if (gesture is { Kind: GestureKind.Click or GestureKind.DoubleClick }
            && _actions.IsBackClick(gesture.Button, gesture.Modifiers))
        {
            BackClicked?.Invoke();
        }
    }

    public void PointerMoved(ScreenPoint point)
    {
        _cursor = point;
        _gestures.Handle(_recognizer.Move(point), _viewport);
    }

    /// <summary>Something over the world takes the mouse: what is held does nothing more until it is pressed again.</summary>
    public void CancelGesture() => _gestures.Handle(_recognizer.Cancel(), _viewport);

    /// <summary>The pointer left the window: with no known position the edges cannot scroll.</summary>
    public void PointerLeft() => _cursor = null;

    /// <summary>The wheel zooms towards the point under the cursor, or under the centre of the view if the cursor was never seen.</summary>
    public void Wheel(float steps, KeyModifiers modifiers)
    {
        var zoom = _actions.ZoomOfWheel(modifiers, steps);
        if (zoom != 0)
        {
            _gestures.Wheel(zoom, _cursor ?? CentreOf(_viewport), _viewport);
        }
    }

    public void LoseFocus()
    {
        _actions.ReleaseAll();
        _zoomSteps = 0;
        PointerLeft();
        _gestures.Handle(_recognizer.LoseFocus(), _viewport);
    }

    public void Tick(TimeSpan elapsed)
    {
        var edges = _cursor is { } cursor ? _gestures.EdgeMoves(cursor, _viewport) : CameraMoves.None;
        Rig.Update(_actions.Moves() | edges, _zoomSteps, elapsed);
        _zoomSteps = 0;
        TakeSnapshot();
    }

    private void TakeSnapshot()
    {
        _effective = Rig.Effective;
        _clip = CameraClipping.For(_settings, _effective.DistanceM);
        _projection = new CameraProjection(_effective, Rig.PivotHeightM, _viewport, _clip);
        var (min, max) = _projection.VisibleGround(_mapSizeM);
        _uploadFocus = new UploadFocus(new WorldPoint((float)_effective.PivotX, (float)_effective.PivotZ), min, max);
    }

    private static double AspectOf(CameraViewport viewport) =>
        viewport.HeightPx > 0 ? (double)viewport.WidthPx / viewport.HeightPx : 0;

    private static ScreenPoint CentreOf(CameraViewport viewport) => new(viewport.WidthPx / 2f, viewport.HeightPx / 2f);
}
