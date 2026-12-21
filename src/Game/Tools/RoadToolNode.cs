using System;
using System.Collections.Generic;
using System.Numerics;
using Godot;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Tools;

/// <summary>What the roads tool node needs of the valley.</summary>
/// <param name="Camera">The camera whose rays the cursor is cast through.</param>
/// <param name="Picker">Finds the ground under a ray.</param>
/// <param name="ReachM">How far along the ray the ground is looked for.</param>
/// <param name="Selector">Says whether the roads tool is the active one.</param>
/// <param name="Plan">The plan of the roads tool.</param>
/// <param name="Ground">The relief the plan is drawn on.</param>
/// <param name="Marks">What the drawing shows of <paramref name="Plan"/>, with the rules of the roads its pieces are cut with.</param>
/// <param name="SampleStepM">The longest edge of the triangles of the plan, so they follow the relief.</param>
/// <param name="Worker">Where the triangles of the plan are worked out: the worker of the valley (story 063).</param>
/// <param name="Magnet">What the magnet of Trazar reads (story 045).</param>
public sealed record RoadToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    TerrainHeightSampler Ground,
    PlanMarkModel Marks,
    float SampleStepM,
    IPreviewWorker Worker,
    RoadMagnetSetup Magnet);

/// <summary>What the magnet of the roads tool reads of the valley (story 045).</summary>
/// <param name="Parameters">Those of the drawing tools data (story 042), with the node spacing of the roads.</param>
/// <param name="Network">The network of the last publication the valley took; null before the first.</param>
/// <param name="Rules">The limits of a junction and the width of the road drawn, for the announcement (story 044).</param>
/// <param name="Resolver">Resolves the keys of the magnet with the profile of the active sub-tool.</param>
public sealed record RoadMagnetSetup(
    RoadMagnetParameters Parameters, Func<PublishedRoadNetwork?> Network, MagnetJoinRules Rules, ActionResolver Resolver);

/// <summary>
/// The roads tool in the valley (story 018a-1): forwards the click and the Enter key to <see cref="RoadToolInput"/> and
/// draws the plan it builds. The point under the cursor is the one of <see cref="TerrainPicker"/>, over the replica of
/// the relief, and the magnet sticks it to what is near (story 045): <see cref="RoadMagnetCursor"/> decides, the
/// <see cref="MagnetMarker"/> draws. No rules here.
/// </summary>
public partial class RoadToolNode : Node3D
{
    private PlanDrawing _drawing = null!;
    private MagnetMarker _marker = null!;
    private GodotInputAdapter _keys = null!;
    private RoadMagnetCursor? _magnet;
    private bool _pointerOutside;
    private Camera3D _camera = null!;
    private TerrainPicker _picker = null!;
    private double _reachM;
    private ToolPlan _plan = null!;
    private PlanMarkModel _marks = null!;
    private RoadToolInput? _input;
    private ITextCatalogue _catalogue = null!;
    private IReadOnlyList<PlanMark>? _drawnMarks;
    private bool _languageChanged;
    private string? _reportedFailure;

    public override void _Ready()
    {
        _drawing = new PlanDrawing();
        AddChild(_drawing);
        _marker = new MagnetMarker();
        AddChild(_marker);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the roads tool.</summary>
    public void Attach(RoadToolSetup world)
    {
        (_camera, _picker, _reachM, _plan) = (world.Camera, world.Picker, world.ReachM, world.Plan);
        _catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _catalogue.LanguageChanged += () => _languageChanged = true;
        _marks = world.Marks;
        _drawing.Attach(world.Ground, world.SampleStepM, _catalogue, world.Worker);
        _marker.Attach(world.Ground, _catalogue);
        var magnet = world.Magnet;
        _magnet = new RoadMagnetCursor(new RoadMagnetCursorSetup(
            magnet.Parameters, world.Selector, world.Plan, magnet.Network, magnet.Rules, magnet.Resolver, GroundUnder,
            new CameraMagnetScreen(_camera, world.Ground)));
        _input = new RoadToolInput(world.Selector, world.Plan, GroundUnder, _magnet.ResolveAt);
        Subscribe();
    }

    public override void _ExitTree() => Unsubscribe();

    /// <summary>
    /// What the preview answered for the plan; null while it calculates. An answer for another version of the plan
    /// counts as none. The same entry the real query will use (story 018b-1).
    /// </summary>
    public void ShowResult(PreviewResult? result) => _marks.Show(result);

    // The model gives the same list while nothing changes, and rebuilds its pieces with it, so drawing again is a
    // reference comparison.
    public override void _Process(double delta)
    {
        if (_input is null)
        {
            return;
        }

        var language = _languageChanged;
        _languageChanged = false;
        ShowMagnet(language);
        var marks = _marks.Marks;
        if (ReferenceEquals(marks, _drawnMarks) && !language)
        {
            return;
        }

        _drawnMarks = marks;
        _drawing.Redraw(marks, _marks.Pieces);
        ReportCutFailure(_marks.PiecesFailure);
    }

    // The cursor over the interface or out of the window is over no ground (rule 11).
    private void ShowMagnet(bool languageChanged)
    {
        var viewport = GetViewport();
        var mouse = viewport.GetMousePosition();
        ScreenPoint? cursor = _pointerOutside || viewport.GuiGetHoveredControl() is not null
            ? null
            : new ScreenPoint(mouse.X, mouse.Y);
        var transform = _camera.GlobalTransform;
        var pose = new MagnetCameraPose(ToNumerics(transform.Origin), ToNumerics(-transform.Basis.Z));
        if (_magnet!.Frame(cursor, pose))
        {
            _marker.Show(_magnet.Shown);
        }
        else if (languageChanged)
        {
            _marker.Retext();
        }
    }

    private void Subscribe()
    {
        _keys.KeyPressed += OnKeyPressed;
        _keys.KeyReleased += OnKeyReleased;
        _keys.FocusLost += OnFocusLost;
        _keys.PointerLeft += OnPointerLeft;
        _keys.PointerMoved += OnPointerMoved;
    }

    private void Unsubscribe()
    {
        if (_magnet is null)
        {
            return;
        }

        _keys.KeyPressed -= OnKeyPressed;
        _keys.KeyReleased -= OnKeyReleased;
        _keys.FocusLost -= OnFocusLost;
        _keys.PointerLeft -= OnPointerLeft;
        _keys.PointerMoved -= OnPointerMoved;
    }

    // A text field with the keyboard keeps its keys (camera and controls, rule 15); releases always pass.
    private void OnKeyPressed(KeyPress press)
    {
        if (!_keys.TextFieldHasFocus)
        {
            _magnet!.KeyChanged(press, down: true);
        }
    }

    private void OnKeyReleased(string physicalKey) => _magnet!.KeyChanged(new KeyPress(physicalKey, string.Empty), down: false);

    private void OnFocusLost() => _magnet!.ReleaseAll();

    private void OnPointerLeft() => _pointerOutside = true;

    private void OnPointerMoved(ScreenPoint point) => _pointerOutside = false;

    // Told when it changes, not every redraw: the marks are still drawn without their pieces.
    private void ReportCutFailure(string? failure)
    {
        if (failure is not null && failure != _reportedFailure)
        {
            GD.PushWarning($"The plan could not be cut into pieces: {failure}");
        }

        _reportedFailure = failure;
    }

#if TOOLS
    // TOOLS is defined by Godot only in editor and Debug builds, so exported releases carry no sample entry point.
    /// <summary>Shows a fixed answer over the plan as it is, for the captures: 'mixed', 'calculating' or 'failed'.</summary>
    public void ShowSample(string name) => ShowResult(PlanMarkSamples.Of(name, _plan));
#endif

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_input is null)
        {
            return;
        }

        var used = @event switch
        {
            InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click =>
                _input.Click(new ScreenPoint(click.Position.X, click.Position.Y), click.DoubleClick),
            InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Enter or Key.KpEnter } => _input.Finish(),
            _ => false,
        };
        if (used)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private System.Numerics.Vector3? GroundUnder(ScreenPoint point)
    {
        var screen = new Godot.Vector2(point.X, point.Y);
        var origin = _camera.ProjectRayOrigin(screen);
        var direction = _camera.ProjectRayNormal(screen);
        var ray = new CameraRay(
            new System.Numerics.Vector3(origin.X, origin.Y, origin.Z),
            new System.Numerics.Vector3(direction.X, direction.Y, direction.Z));
        return _picker.PointUnder(ray, _reachM);
    }

    private static System.Numerics.Vector3 ToNumerics(Godot.Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    // How the camera of the frame sees the ground, for the magnet (camera and controls, rules 10 and F3).
    private sealed class CameraMagnetScreen(Camera3D camera, TerrainHeightSampler ground) : IMagnetCursorScreen
    {
        // Universal: heights of the network are in tenths of a millimetre (ADR-0016 D2), points in millimetres.
        private const float TenthMillimetresPerMetre = 10_000f;
        private const float MillimetresPerMetre = 1000f;

        private Godot.Vector2 _cursor;
        private Godot.Vector3 _ground;

        public double MetresPerPixelAtCursor => MetresPerPixelOf(_ground);

        public void Aim(ScreenPoint cursor, System.Numerics.Vector3 ground) =>
            (_cursor, _ground) = (new Godot.Vector2(cursor.X, cursor.Y), new Godot.Vector3(ground.X, ground.Y, ground.Z));

        public double MetresPerPixelAt(Mm2 point) => MetresPerPixelOf(WorldOf(point, null));

        public double? PixelsFromCursor(Mm2 point, int? heightTenthMm)
        {
            var world = WorldOf(point, heightTenthMm);
            return camera.IsPositionBehind(world) ? null : camera.UnprojectPosition(world).DistanceTo(_cursor);
        }

        private double MetresPerPixelOf(Godot.Vector3 world)
        {
            var transform = camera.GlobalTransform;
            var depth = (world - transform.Origin).Dot(-transform.Basis.Z);
            return CameraProjection.MetresPerPixel(depth, camera.Fov, (int)camera.GetViewport().GetVisibleRect().Size.Y);
        }

        private Godot.Vector3 WorldOf(Mm2 point, int? heightTenthMm)
        {
            var (x, z) = (point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre);
            var y = heightTenthMm is { } tenths ? tenths / TenthMillimetresPerMetre : ground.HeightAt(new WorldPoint(x, z));
            return new Godot.Vector3(x, y, z);
        }
    }
}
