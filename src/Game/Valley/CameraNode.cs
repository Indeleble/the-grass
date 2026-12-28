using System;
using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Input;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>
/// The camera of the valley (story 019b-3): forwards the events of the input to the controller of <c>Presentation</c>
/// and copies what it sees to the camera of the engine. No camera logic here (ADR-0011, ADR-0017 D6).
/// </summary>
public partial class CameraNode : Camera3D
{
    private GodotInputAdapter _input = null!;
    private PivotMarker _marker = null!;
    private CameraController? _controller;

    // Technical value: the id of the action "back" in the controls of data/.
    private const string BackAction = "back";

    // The keys of the clock (story 026): resolved with the same controls as the camera's, and handed to the clock.
    private ActionResolver _resolver = null!;
    private InputProfile _profile = null!;
    private TimeActions _timeActions = null!;

    public override void _Ready()
    {
        _input = GetNode<GodotInputAdapter>("../Input");
        _marker = GetNode<PivotMarker>("../PivotMarker");
    }

    /// <summary>The valley exists: the camera stands over its centre, as the data of the camera say, and listens.</summary>
    public void Attach(TerrainHeightSampler ground, IWaterSurfaceView water, TerrainHeightLayout layout, HostedGame game)
    {
        var settings = CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content));
        var controls = ControlsDataConversion.Convert(BaseGameContent.Controls(game.Content));
        var side = layout.WidthCells * layout.CellSideMetres;
        var size = GetViewport().GetVisibleRect().Size;
        // The water mirror is fed by the valley's feed with every publication (story 038).
        var world = new CameraWorld(
            ground, layout, water, side, new CameraViewport(settings.FieldOfViewDeg, (int)size.X, (int)size.Y));

        _controller = new CameraController(settings, controls, world, new EngineRealTime());
        _marker.Attach(BaseGameContent.DrawingTool(game.Content).PlanView);
        _controller.Rig.FlyTo(side / 2, side / 2, reduceMotion: true);

        _resolver = new ActionResolver(controls.Catalogue, controls.Bindings, controls.MovementKeys);
        _profile = controls.Catalogue.Profiles.Single(profile => profile.Id == ToolSelector.NoToolProfileId);
        _timeActions = new TimeActions(game.Clock, TimeSettingsBootstrap.Settings(game.Content).Speeds.Count);
        Subscribe();
    }

    /// <summary>
    /// Escape, or a right click that was not a drag, outside a text field: the "back" of the tools (story 081b). Escape is
    /// resolved with <see cref="ActiveProfile"/>.
    /// </summary>
    public event Action<BackTrigger>? BackRequested;

    /// <summary>
    /// The profile of the active tool, to resolve "back" with and to know which keys it takes from the movement;
    /// without one, the profile with no tool.
    /// </summary>
    public Func<InputProfile>? ActiveProfile { get; set; }

    /// <summary>While its dialog is open, neither the camera nor the clock takes a key (rule 15).</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>What the render uploads first: the pivot and the ground in view (valid once <see cref="Attach"/> has run).</summary>
    public UploadFocus UploadFocus => _controller!.UploadFocus;

    /// <summary>
    /// Flies to a point of the map, in metres (rule 7 of the camera). No setting of reduced motion exists in the game
    /// yet, so it always flies.
    /// </summary>
    public void FlyTo(double x, double z) => _controller!.FlyTo(x, z, reduceMotion: false);

    /// <summary>
    /// Presses or releases a physical key of the camera straight into the controller, as the player's keyboard would but
    /// with no event of the engine. Only the probe of the frame budget calls it (story 035).
    /// </summary>
    public void ProbeKey(string physicalKey, bool down) =>
        _controller!.KeyChanged(new KeyPress(physicalKey, string.Empty), down);

    public override void _Process(double delta)
    {
        if (_controller is not { } controller)
        {
            return;
        }

        // With a dialog open the camera does not move, neither by the edge of the screen nor by a key already held,
        // and a drag under way ends there.
        if (DialogGuard?.Blocks == true)
        {
            controller.CancelGesture();
        }
        else
        {
            controller.Tick(TimeSpan.FromSeconds(delta));
        }

        CopyToEngine(controller);
        ShowMarker(controller);
    }

    public override void _ExitTree() => Unsubscribe();

    private void CopyToEngine(CameraController controller)
    {
        var projection = controller.Projection;
        var view = projection.View;
        var clip = controller.Clip;

        // The columns of the basis are the right, the up and the back of the view.
        var basis = new Basis(
            new Vector3(view.M11, view.M21, view.M31),
            new Vector3(view.M12, view.M22, view.M32),
            new Vector3(view.M13, view.M23, view.M33));
        Transform = new Transform3D(basis, new Vector3(projection.Position.X, projection.Position.Y, projection.Position.Z));
        Fov = (float)controller.FieldOfViewDeg;
        Near = (float)clip.NearM;
        Far = (float)clip.FarM;
    }

    private void ShowMarker(CameraController controller)
    {
        if (controller.OrbitPoint is not { } point)
        {
            _marker.Hide();
            return;
        }

        var depth = controller.Projection.DepthOf(point);
        var metresPerPixel = (float)CameraProjection.MetresPerPixel(depth, controller.FieldOfViewDeg, controller.ViewHeightPx);
        _marker.ShowAt(new Vector3(point.X, point.Y, point.Z), metresPerPixel);
    }

    private void Subscribe()
    {
        _controller!.BackClicked += OnBackClicked;
        _input.KeyPressed += OnKeyPressed;
        _input.KeyReleased += OnKeyReleased;
        _input.ButtonPressed += OnButtonPressed;
        _input.ButtonReleased += OnButtonReleased;
        _input.PointerMoved += OnPointerMoved;
        _input.WheelTurned += OnWheelTurned;
        _input.FocusLost += OnFocusLost;
        _input.PointerLeft += OnPointerLeft;
        GetViewport().SizeChanged += OnViewportResized;
    }

    private void Unsubscribe()
    {
        if (_controller is null)
        {
            return;
        }

        _controller.BackClicked -= OnBackClicked;
        _input.KeyPressed -= OnKeyPressed;
        _input.KeyReleased -= OnKeyReleased;
        _input.ButtonPressed -= OnButtonPressed;
        _input.ButtonReleased -= OnButtonReleased;
        _input.PointerMoved -= OnPointerMoved;
        _input.WheelTurned -= OnWheelTurned;
        _input.FocusLost -= OnFocusLost;
        _input.PointerLeft -= OnPointerLeft;
        GetViewport().SizeChanged -= OnViewportResized;
    }

    // The adapter already drops the repeat events of a held key, so each press here is a real one.
    private void OnKeyPressed(KeyPress press)
    {
        var textFieldFocused = _input.TextFieldHasFocus;
        var profile = ActiveProfile?.Invoke() ?? _profile;
        // Asked before "back", which closes the dialog: the key that closes it goes no further.
        if (DialogGuard?.Delivers(down: true) != false)
        {
            _controller!.KeyChanged(press, down: true, textFieldFocused, profile);
            if (_resolver.TryResolve(_profile, press, InputGesture.Press, Unconditioned.Instance, out var action))
            {
                _timeActions.Handle(action, textFieldFocused);
            }
        }

        // With a text field active, Escape is the field's (CA-H081b-3).
        if (!textFieldFocused
            && _resolver.TryResolve(profile, press, InputGesture.Press, Unconditioned.Instance, out var back)
            && back == BackAction)
        {
            BackRequested?.Invoke(BackTrigger.Escape);
        }
    }

    private void OnBackClicked() => BackRequested?.Invoke(BackTrigger.RightClick);

    private void OnKeyReleased(string physicalKey) =>
        _controller!.KeyChanged(new KeyPress(physicalKey, string.Empty), down: false);

    private void OnButtonPressed(PointerButton button, ScreenPoint point, KeyModifiers modifiers) =>
        _controller!.ButtonChanged(button, point, modifiers, down: true, overInterface: GetViewport().GuiGetHoveredControl() is not null);

    private void OnButtonReleased(PointerButton button, ScreenPoint point) =>
        _controller!.ButtonChanged(button, point, KeyModifiers.None, down: false);

    private void OnPointerMoved(ScreenPoint point)
    {
        // The movement may arrive before the frame that sees the dialog. The pointer is still followed, so the edges
        // scroll from where it is once the dialog closes.
        if (DialogGuard?.Blocks == true)
        {
            _controller!.CancelGesture();
        }

        _controller!.PointerMoved(point);
    }

    private void OnWheelTurned(float steps, KeyModifiers modifiers, ScreenPoint point)
    {
        _controller!.PointerMoved(point);
        _controller.Wheel(steps, modifiers);
    }

    private void OnFocusLost() => _controller!.LoseFocus();

    private void OnPointerLeft() => _controller!.PointerLeft();

    private void OnViewportResized()
    {
        var size = GetViewport().GetVisibleRect().Size;
        _controller!.Resize((int)size.X, (int)size.Y);
    }
}
