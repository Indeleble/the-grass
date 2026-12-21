using System.Collections.Generic;
using System.Numerics;
using Godot;
using TheGrass.Game.Text;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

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
public sealed record RoadToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    TerrainHeightSampler Ground,
    PlanMarkModel Marks,
    float SampleStepM,
    IPreviewWorker Worker);

/// <summary>
/// The roads tool in the valley (story 018a-1): forwards the click and the Enter key to <see cref="RoadToolInput"/> and
/// draws the plan it builds. The point under the cursor is the one of <see cref="TerrainPicker"/>, over the replica of
/// the relief. No rules here.
/// </summary>
public partial class RoadToolNode : Node3D
{
    private PlanDrawing _drawing = null!;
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
    }

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the roads tool.</summary>
    public void Attach(RoadToolSetup world)
    {
        (_camera, _picker, _reachM, _plan) = (world.Camera, world.Picker, world.ReachM, world.Plan);
        _catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _catalogue.LanguageChanged += () => _languageChanged = true;
        _marks = world.Marks;
        _drawing.Attach(world.Ground, world.SampleStepM, _catalogue, world.Worker);
        _input = new RoadToolInput(world.Selector, world.Plan, GroundUnder);
    }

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

        var marks = _marks.Marks;
        if (ReferenceEquals(marks, _drawnMarks) && !_languageChanged)
        {
            return;
        }

        (_drawnMarks, _languageChanged) = (marks, false);
        _drawing.Redraw(marks, _marks.Pieces);
        ReportCutFailure(_marks.PiecesFailure);
    }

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
}
