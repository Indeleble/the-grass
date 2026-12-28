using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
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
/// <param name="Look">How the plan looks, as data/ says.</param>
/// <param name="MagnetLook">How the mark of the magnet looks, as data/ says.</param>
/// <param name="TextLook">How a text that keeps its size on the screen looks: that of the mark of the queue (2b-3).</param>
/// <param name="ErasuresPending">Whether Edit has marks not confirmed: no point is placed while it does.</param>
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
    RoadMagnetSetup Magnet,
    PlanViewParameters Look,
    MagnetViewParameters MagnetLook,
    TrenchViewParameters TextLook,
    Func<bool> ErasuresPending);

/// <summary>What the magnet of the roads tool reads of the valley (story 045).</summary>
/// <param name="Parameters">Those of the drawing tools data (story 042), with the node spacing of the roads.</param>
/// <param name="Network">The network of the last publication the valley took; null before the first.</param>
/// <param name="Rules">The limits of a junction and the width of the road drawn, for the announcement (story 044).</param>
/// <param name="Resolver">Resolves the keys of the magnet with the profile of the active sub-tool.</param>
public sealed record RoadMagnetSetup(
    RoadMagnetParameters Parameters, Func<PublishedRoadNetwork?> Network, MagnetJoinRules Rules, ActionResolver Resolver);

/// <summary>
/// The roads tool in the valley (story 018a-1): forwards the click, the Enter key, the keys of the curves and "back" to
/// <see cref="RoadToolInput"/>, tells when they ask to confirm (story 081a) and draws the plan it builds. The point under
/// the cursor is the one of <see cref="TerrainPicker"/>, over the replica of
/// the relief, and the magnet sticks it to what is near (story 045): <see cref="RoadMagnetCursor"/> decides, the
/// <see cref="MagnetMarker"/> draws. No rules here.
/// </summary>
public partial class RoadToolNode : Node3D
{
    private PlanDrawing _drawing = null!;
    private MagnetMarker _marker = null!;
    private QueuedPlanMarks _queued = null!;
    private GodotInputAdapter _keys = null!;
    private RoadMagnetCursor? _magnet;
    private bool _pointerOutside;
    private Camera3D _camera = null!;
    private TerrainPicker _picker = null!;
    private double _reachM;
    private ToolPlan _plan = null!;
    private PlanMarkModel _marks = null!;
    private Func<bool> _erasuresPending = null!;
    private RoadToolInput? _input;
    private ActionResolver _resolver = null!;
    private ITextCatalogue _catalogue = null!;
    private IReadOnlyList<PlanMark>? _drawnMarks;
    private PlanGhost? _drawnGhost;
    private bool _languageChanged;
    private LanguageSubscription? _language;
    private string? _reportedFailure;
    private string? _reportedGhostFailure;

    public override void _Ready()
    {
        _drawing = new PlanDrawing();
        AddChild(_drawing);
        _marker = new MagnetMarker();
        AddChild(_marker);
        _queued = new QueuedPlanMarks();
        AddChild(_queued);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>While its dialog is open, Enter accepts it instead of the plan and no key reaches the magnet (rule 15).</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>The curves of the map, to be set before <see cref="Attach"/>; without them the curve mode is not offered.
    /// </summary>
    public RoadCurves? Curves { get; set; }

    /// <summary>Where the announcement of the magnet is drawn; null while there is none.</summary>
    public ScreenRect? AnnouncementOnScreen() => _marker.AnnouncementOnScreen();

    /// <summary>"Back" for the gesture of a curve first, and only without one for <paramref name="otherwise"/>.</summary>
    public void Back(BackTrigger trigger, Action<BackTrigger> otherwise)
    {
        if (_input is null)
        {
            otherwise(trigger);
            return;
        }

        _input.Back(trigger, otherwise);
    }

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the roads tool.</summary>
    public void Attach(RoadToolSetup world)
    {
        (_camera, _picker, _reachM, _plan) = (world.Camera, world.Picker, world.ReachM, world.Plan);
        _catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _language = new LanguageSubscription(_catalogue, () => _languageChanged = true);
        _marks = world.Marks;
        _erasuresPending = world.ErasuresPending;
        _drawing.Attach(new PlanDrawingSetup(world.Ground, world.SampleStepM, _catalogue, world.Worker, world.Look));
        _marker.Attach(world.Ground, _catalogue, world.MagnetLook);
        _queued.Attach(world.Ground, _catalogue, world.Look, world.TextLook, world.SampleStepM);
        var magnet = world.Magnet;
        _magnet = new RoadMagnetCursor(new RoadMagnetCursorSetup(
            magnet.Parameters, world.Selector, world.Plan, magnet.Network, magnet.Rules, magnet.Resolver, GroundUnder,
            new ProjectedMagnetScreen(new CameraMagnetProjection(_camera), HeightOf(world.Ground)), world.Marks));
        _resolver = magnet.Resolver;
        _input = new RoadToolInput(world.Selector, world.Plan, GroundUnder, _magnet.ResolveAt, curve: Curves?.Limits)
        {
            ErasuresPending = world.ErasuresPending,
            Area = Curves?.Area,
        };
        _input.Refused += reason => Refused?.Invoke(reason);
        _input.ConfirmRequested += () => ConfirmRequested?.Invoke();
        Subscribe();
    }

    /// <summary>Enter, or a click on the last point, asks to confirm the plan, as the button of the panel (story 081a).</summary>
    public event Action? ConfirmRequested;

    /// <summary>A click placed nothing: the id of the text that says why, for next to the cursor (story 141).</summary>
    public event Action<string>? Refused;

    public override void _ExitTree() => Unsubscribe();

    /// <summary>
    /// What the preview answered for the plan; null while it calculates. An answer for another version of the plan
    /// counts as none. The same entry the real query will use (story 018b-1).
    /// </summary>
    public void ShowResult(PreviewResult? result) => _marks.Show(result);

    /// <summary>The confirmed plans whose order still waits, with the tool open or closed (story 018b-2b-3).</summary>
    public void ShowQueued(IReadOnlyList<IReadOnlyList<IReadOnlyList<System.Numerics.Vector2>>> plans) =>
        _queued.Draw(plans);

    // The model gives the same list and the same ghost while nothing changes, and rebuilds its pieces with them, so
    // drawing again is a reference comparison. The magnet moves the ghost first (story 046b).
    public override void _Process(double delta)
    {
        if (_input is null)
        {
            return;
        }

        var language = _languageChanged;
        _languageChanged = false;
        if (language)
        {
            _queued.Retext();
        }

        ShowMagnet(language);
        var (marks, ghost) = (_marks.Marks, _marks.Ghost);
        if (ReferenceEquals(marks, _drawnMarks) && ReferenceEquals(ghost, _drawnGhost) && !language)
        {
            return;
        }

        (_drawnMarks, _drawnGhost) = (marks, ghost);
        if (ghost is null)
        {
            // Becoming pending, or ceasing to be, gives other marks, so it is drawn again.
            _drawing.Redraw(marks, _marks.Pieces, ghost: false, _marks.IsPending);
        }
        else
        {
            // While there is a ghost its pieces are those of the plan with the click; its part says "calculating".
            _drawing.Redraw([.. marks, ghost.Mark], ghost.Pieces, ghost: true);
        }

        Report(_marks.PiecesFailure, ref _reportedFailure, "The plan could not be cut into pieces");
        Report(_marks.GhostFailure, ref _reportedGhostFailure, "The ghost of the plan could not be cut into pieces");
    }

    // The cursor over the interface or out of the window is over no ground (rule 11). With marks pending the click places
    // no point, so neither the magnet nor the ghost show one.
    private void ShowMagnet(bool languageChanged)
    {
        var viewport = GetViewport();
        var mouse = viewport.GetMousePosition();
        ScreenPoint? cursor = _pointerOutside || viewport.GuiGetHoveredControl() is not null || _erasuresPending()
            ? null
            : new ScreenPoint(mouse.X, mouse.Y);
        var transform = _camera.GlobalTransform;
        var pose = new MagnetCameraPose(
            ToNumerics(transform.Origin), ToNumerics(-transform.Basis.Z), viewport.GetVisibleRect().Size.Y, _camera.Fov);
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

        _language?.Dispose();
        _keys.KeyPressed -= OnKeyPressed;
        _keys.KeyReleased -= OnKeyReleased;
        _keys.FocusLost -= OnFocusLost;
        _keys.PointerLeft -= OnPointerLeft;
        _keys.PointerMoved -= OnPointerMoved;
    }

    // A text field with the keyboard keeps its keys (camera and controls, rule 15); releases always pass.
    private void OnKeyPressed(KeyPress press)
    {
        if (!_keys.TextFieldHasFocus && DialogGuard?.Delivers(down: true) != false)
        {
            _magnet!.KeyChanged(press, down: true);
            _input!.KeyPressed(press, _resolver);
        }
    }

    private void OnKeyReleased(string physicalKey) => _magnet!.KeyChanged(new KeyPress(physicalKey, string.Empty), down: false);

    private void OnFocusLost() => _magnet!.ReleaseAll();

    private void OnPointerLeft() => _pointerOutside = true;

    private void OnPointerMoved(ScreenPoint point) => _pointerOutside = false;

    // Told when it changes, not every redraw: the marks are still drawn without their pieces.
    private static void Report(string? failure, ref string? reported, string what)
    {
        if (failure is not null && failure != reported)
        {
            GD.PushWarning($"{what}: {failure}");
        }

        reported = failure;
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
            InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Enter or Key.KpEnter } =>
                DialogGuard?.Confirm(_input.Confirm) ?? _input.Confirm(),
            _ => false,
        };
        if (used)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private System.Numerics.Vector3? GroundUnder(ScreenPoint point) =>
        CursorGround.Under(_camera, _picker, _reachM, point);

    /// <summary>How many metres a pixel covers at a point of the world (F3 of camera and controls).</summary>
    internal static double MetresPerPixelAt(Camera3D camera, System.Numerics.Vector3 world)
    {
        var transform = camera.GlobalTransform;
        var depth = (new Godot.Vector3(world.X, world.Y, world.Z) - transform.Origin).Dot(-transform.Basis.Z);
        return CameraProjection.MetresPerPixel(depth, camera.Fov, (int)camera.GetViewport().GetVisibleRect().Size.Y);
    }

    private static System.Numerics.Vector3 ToNumerics(Godot.Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static Func<float, float, float> HeightOf(TerrainHeightSampler ground) =>
        (x, z) => ground.HeightAt(new WorldPoint(x, z));

    // How the camera of the frame projects the world, for the magnet (camera and controls, rules 10 and F3).
    private sealed class CameraMagnetProjection(Camera3D camera) : IMagnetProjection
    {
        public System.Numerics.Vector2? ToScreen(System.Numerics.Vector3 world)
        {
            var point = new Godot.Vector3(world.X, world.Y, world.Z);
            if (camera.IsPositionBehind(point))
            {
                return null;
            }

            var screen = camera.UnprojectPosition(point);
            return new System.Numerics.Vector2(screen.X, screen.Y);
        }

        public double MetresPerPixelAt(System.Numerics.Vector3 world) => RoadToolNode.MetresPerPixelAt(camera, world);
    }
}
