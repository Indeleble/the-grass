using System.Collections.Generic;
using System.Numerics;
using Godot;
using TheGrass.Game.Text;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Preview;

namespace TheGrass.Game.Tools;

/// <summary>What the roads tool node needs of the valley.</summary>
/// <param name="Camera">The camera whose rays the cursor is cast through.</param>
/// <param name="Picker">Finds the ground under a ray.</param>
/// <param name="ReachM">How far along the ray the ground is looked for.</param>
/// <param name="Selector">Says whether the roads tool is the active one.</param>
/// <param name="Plan">The plan of the roads tool.</param>
/// <param name="Ground">The relief the plan is drawn on.</param>
/// <param name="WidthM">The width of the strip.</param>
/// <param name="SampleStepM">The distance between the samples of the strip along a stroke.</param>
public sealed record RoadToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    TerrainHeightSampler Ground,
    float WidthM,
    float SampleStepM);

/// <summary>
/// The roads tool in the valley (story 018a-1): forwards the click and the Enter key to <see cref="RoadToolInput"/> and
/// draws the plan it builds. The point under the cursor is the one of <see cref="TerrainPicker"/>, over the replica of
/// the relief. No rules here.
/// </summary>
public partial class RoadToolNode : Node3D
{
    private static readonly TextKey CalculatingKey = new("tools.status.calculating");
    private static readonly TextKey QueryFailedKey = new("tools.status.query_failed");

    private static readonly Dictionary<PlanPartClass, TextKey> ClassKeys = new()
    {
        [PlanPartClass.Buildable] = new("tools.class.buildable"),
        [PlanPartClass.Adjusted] = new("tools.class.adjusted"),
        [PlanPartClass.NotBuildable] = new("tools.class.not_buildable"),
    };

    private PlanDrawing _drawing = null!;
    private Camera3D _camera = null!;
    private TerrainPicker _picker = null!;
    private double _reachM;
    private ToolPlan _plan = null!;
    private RoadToolInput? _input;
    private ITextCatalogue _catalogue = null!;
    private PreviewResult? _result;
    private bool _stale = true;
    private int _drawnVersion = -1;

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
        _catalogue.LanguageChanged += () => _stale = true;
        _drawing.Attach(world.Ground, world.WidthM, world.SampleStepM);
        _input = new RoadToolInput(world.Selector, world.Plan, GroundUnder);
    }

    /// <summary>
    /// What the preview answered for the plan; null while it calculates. An answer for another version of the plan
    /// counts as none. The same entry the real query will use (story 018b-1).
    /// </summary>
    public void ShowResult(PreviewResult? result)
    {
        _result = result;
        _stale = true;
    }

    public override void _Process(double delta)
    {
        if (_input is null || (!_stale && _drawnVersion == _plan.Version))
        {
            return;
        }

        (_drawnVersion, _stale) = (_plan.Version, false);
        _drawing.Redraw(_plan, MarksOfTheResult());
    }

#if DEBUG
    /// <summary>Shows a fixed answer over the plan as it is, for the captures: 'mixed', 'calculating' or 'failed'.</summary>
    public void ShowSample(string name) => ShowResult(PreviewSamples.Of(name, _plan));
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

    // Without a current answer every part says "calculating"; with a failed one, that the plan could not be checked.
    private PlanMarks MarksOfTheResult()
    {
        if (_result is not { Version: var version, Evaluation: { } evaluation } || version != _plan.Version)
        {
            return Unknown(_result is { Succeeded: false } ? QueryFailedKey : CalculatingKey);
        }

        var parts = new List<PartMark>(evaluation.Parts.Count);
        foreach (var part in evaluation.Parts)
        {
            parts.Add(new PartMark(part.Class, TextOf(part)));
        }

        return new PlanMarks(parts, new PartMark(null, string.Empty));
    }

    private PlanMarks Unknown(TextKey status) => new([], new PartMark(null, _catalogue.Text(status)));

    private string TextOf(PlanPart part)
    {
        var lines = new List<string> { _catalogue.Text(ClassKeys[part.Class]) };
        foreach (var reason in part.Reasons)
        {
            lines.Add(_catalogue.Text(new TextKey("tools.reason." + reason.Code)));
        }

        return string.Join('\n', lines);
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
