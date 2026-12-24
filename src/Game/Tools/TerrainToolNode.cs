using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Game.Tools;

/// <summary>What the terrain tool node needs of the valley.</summary>
/// <param name="Camera">The camera whose rays the cursor is cast through.</param>
/// <param name="Picker">Finds the ground under a ray.</param>
/// <param name="ReachM">How far along the ray the ground is looked for.</param>
/// <param name="Selector">Says whether the terrain tool is the active one, and with which sub-tool.</param>
/// <param name="Plan">The plan of the terrain tool.</param>
/// <param name="Trench">The width and depth of the next trench.</param>
/// <param name="Ground">The relief the plan is drawn on.</param>
/// <param name="Shape">The map, whose cells the drawing covers.</param>
/// <param name="SampleStepM">The longest edge of the triangles of the plan, so they follow the relief.</param>
/// <param name="Worker">Where the triangles of the plan are worked out: the worker of the valley.</param>
/// <param name="Resolver">Resolves the keys of depth and width with the profile of the active sub-tool.</param>
/// <param name="Quantities">Writes the metres of the label of the cursor.</param>
/// <param name="Dialog">While it is open no key changes the trench (camera and controls, rule 15).</param>
public sealed record TerrainToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    TrenchOptions Trench,
    TerrainHeightSampler Ground,
    GridShape Shape,
    float SampleStepM,
    IPreviewWorker Worker,
    ActionResolver Resolver,
    QuantityFormatter Quantities,
    IModalDialog Dialog);

/// <summary>
/// The terrain tool in the valley while it excavates (story 088c): forwards the click and the Enter key to
/// <see cref="RoadToolInput"/>, changes the depth and the width with their keys, and draws the trench as
/// <see cref="TrenchMarks"/> says, up to the cursor, with the width and depth next to it. No rules here.
/// </summary>
public partial class TerrainToolNode : Node3D
{
    // Technical values of the greybox: where the texts stand and how big they are. The warning keeps its size on screen
    // whatever the distance, as the trench is traced from high up and a size in metres could not be read from there.
    private const float WarningLiftM = 3f;
    private const float WarningPixelSize = 0.0005f;
    private const int WarningFontSizePx = 48;
    private const int WarningOutlinePx = 12;
    private const float CursorOffsetPx = 20f;
    private const int CursorOutlinePx = 6;

    // Technical values: the ids of behaviour of the actions, which keys give them is data.
    private const string DeeperAction = "height_step_down";
    private const string ShallowerAction = "height_step_up";
    private const string WidenAction = "stroke_width_up";
    private const string NarrowAction = "stroke_width_down";
    private const string WidthWheelAction = "stroke_width_wheel";
    private const string WheelInput = "mouse_wheel";

    // Universal unit conversions, and the decimals the label shows of the width and the depth (story 088c).
    private const int MillimetresPerMetre = 1000;
    private const int WidthDecimals = 1;
    private const int DepthDecimals = 2;
    private const string MetreSymbol = "m";

    private static readonly TextKey UndugKey = TerrainRejectionTexts.Of(TerraformingPlanEvaluator.SegmentNotExcavated);

    private readonly AlwaysMet _conditions = new();
    private readonly List<Label3D> _warnings = [];
    private PlanDrawing _drawing = null!;
    private PlanDrawing _ghostDrawing = null!;
    private Label _cursor = null!;
    private GodotInputAdapter _keys = null!;
    private TerrainToolSetup? _world;
    private TrenchMarks _marks = null!;
    private RoadToolInput _input = null!;
    private ITextCatalogue _catalogue = null!;
    private PreviewResult? _result;
    private bool _stale = true;
    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;
    private float _wheelSteps;
    private int _drawnVersion = -1;
    private (int Version, Mm2 Cursor)? _drawnGhost;
    private (int WidthMm, int Depth)? _written;

    public override void _Ready()
    {
        _drawing = new PlanDrawing();
        AddChild(_drawing);
        _ghostDrawing = new PlanDrawing();
        AddChild(_ghostDrawing);
        var layer = new CanvasLayer();
        AddChild(layer);
        _cursor = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _cursor.AddThemeConstantOverride("outline_size", CursorOutlinePx);
        _cursor.AddThemeColorOverride("font_outline_color", Colors.Black);
        layer.AddChild(_cursor);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>Enter confirms only through it, so that it does nothing while a dialog is open.</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>Enter asks to confirm the plan, as the button of the panel.</summary>
    public event Action? ConfirmRequested;

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the terrain tool.</summary>
    public void Attach(TerrainToolSetup world)
    {
        _world = world;
        _catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _catalogue.LanguageChanged += () => (_stale, _written) = (true, null);
        _marks = new TrenchMarks(world.Shape);
        _drawing.Attach(world.Ground, world.SampleStepM, _catalogue, world.Worker);
        _ghostDrawing.Attach(world.Ground, world.SampleStepM, _catalogue, world.Worker);
        _input = new RoadToolInput(
            world.Selector, world.Plan, GroundUnder, target: new DrawingTarget(ToolKind.Terrain, [SubTool.Excavate]));
        _input.ConfirmRequested += () => ConfirmRequested?.Invoke();
        _keys.KeyPressed += OnKeyPressed;
        _keys.WheelTurned += OnWheelTurned;
        _keys.PointerLeft += OnPointerLeft;
        _keys.PointerMoved += OnPointerMoved;
    }

    public override void _ExitTree()
    {
        if (_world is null)
        {
            return;
        }

        _keys.KeyPressed -= OnKeyPressed;
        _keys.WheelTurned -= OnWheelTurned;
        _keys.PointerLeft -= OnPointerLeft;
        _keys.PointerMoved -= OnPointerMoved;
    }

    /// <summary>What the preview answered for the plan; null while it calculates.</summary>
    public void ShowResult(PreviewResult? result) => (_result, _stale) = (result, true);

    public override void _Process(double delta)
    {
        if (_world is null)
        {
            return;
        }

        DrawPlan(_world);
        FollowCursor(_world);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_world is null)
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

    private bool Excavates => _world!.Selector is { Active: ToolKind.Terrain, ActiveSubTool: SubTool.Excavate };

    private void OnKeyPressed(KeyPress press)
    {
        if (!_keys.TextFieldHasFocus && TryResolve(press, InputGesture.Press, out var action))
        {
            Adjust(action);
        }
    }

    // A wheel notch is one step; the fractions of a touchpad add up to one.
    private void OnWheelTurned(float steps, KeyModifiers modifiers, ScreenPoint point)
    {
        var press = new KeyPress(WheelInput, WheelInput, modifiers);
        if (!TryResolve(press, InputGesture.Wheel, out var action) || action != WidthWheelAction)
        {
            return;
        }

        _wheelSteps += steps;
        while (MathF.Abs(_wheelSteps) >= 1)
        {
            Adjust(_wheelSteps > 0 ? WidenAction : NarrowAction);
            _wheelSteps -= MathF.Sign(_wheelSteps);
        }
    }

    private bool TryResolve(KeyPress press, InputGesture gesture, out string action)
    {
        action = string.Empty;
        return Excavates && !_world!.Dialog.IsOpen
            && _world.Resolver.TryResolve(_world.Selector.ActiveProfile, press, gesture, _conditions, out action);
    }

    private void Adjust(string action)
    {
        var trench = _world!.Trench;
        switch (action)
        {
            case DeeperAction:
                trench.Deepen();
                break;
            case ShallowerAction:
                trench.Shallow();
                break;
            case WidenAction:
                trench.Widen();
                break;
            case NarrowAction:
                trench.Narrow();
                break;
        }
    }

    // Rebuilt only when the plan, the answer or the sub-tool change. With another sub-tool there is nothing to draw.
    private void DrawPlan(TerrainToolSetup world)
    {
        var shown = world.Selector.Options(ToolKind.Terrain).SubTool == SubTool.Excavate;
        var version = shown ? world.Plan.Version : -1;
        if (!_stale && version == _drawnVersion)
        {
            return;
        }

        (_stale, _drawnVersion) = (false, version);
        IEnumerable<PlanStroke> strokes = shown ? PlanConfirmation.StrokesSeen(world.Plan) : [];
        var result = _result?.Version == version ? _result : null;
        var set = _marks.Of(PlanOf(world.Trench, strokes.Where(stroke => stroke.Points.Count > 1)), result);
        // The warning of an undug stretch carries a number, which the drawing of a mark cannot take: it is drawn here.
        var marks = set.Marks.Select(mark => mark with { Texts = [.. mark.Texts.Where(key => key != UndugKey)] });
        _drawing.Redraw([.. marks], set.Pieces, ghost: false);
        ShowWarnings(world, set.Marks, result);
    }

    private static TerraformingPlan PlanOf(TrenchOptions trench, IEnumerable<PlanStroke> strokes) => new(
        TerraformingAction.Excavate, TerraformingForm.Line,
        [.. strokes.Select(stroke => stroke.Points.ToImmutableArray())], trench.WidthMm, trench.Depth);

    private void ShowWarnings(TerrainToolSetup world, IReadOnlyList<PlanMark> marks, PreviewResult? result)
    {
        var used = 0;
        var parts = result?.Evaluation?.Parts;
        for (var part = 0; part < marks.Count && part < (parts?.Count ?? 0); part++)
        {
            foreach (var reason in parts![part].Reasons)
            {
                if (reason.Code == TerraformingPlanEvaluator.SegmentNotExcavated)
                {
                    ShowWarning(world, used++, marks[part], reason.Parameters[0]);
                }
            }
        }

        for (var index = used; index < _warnings.Count; index++)
        {
            _warnings[index].Visible = false;
        }
    }

    private void ShowWarning(TerrainToolSetup world, int index, PlanMark mark, int surfaceM2)
    {
        if (index == _warnings.Count)
        {
            var created = new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                FixedSize = true,
                PixelSize = WarningPixelSize,
                FontSize = WarningFontSizePx,
                OutlineSize = WarningOutlinePx,
            };
            AddChild(created);
            _warnings.Add(created);
        }

        var points = mark.Metres;
        var middle = System.Numerics.Vector2.Lerp(points[(points.Count - 1) / 2], points[points.Count / 2], 0.5f);
        var label = _warnings[index];
        label.Text = _catalogue.Format(UndugKey, TextArguments.Of(("surface", surfaceM2)));
        label.GlobalPosition = new Vector3(
            middle.X, world.Ground.HeightAt(new WorldPoint(middle.X, middle.Y)) + WarningLiftM, middle.Y);
        label.Visible = true;
    }

    // The label and the ghost follow the cursor while it is over the ground, not over the interface.
    private void FollowCursor(TerrainToolSetup world)
    {
        var ground = Excavates && _pointer is { } over && GetViewport().GuiGetHoveredControl() is null
            ? GroundUnder(new ScreenPoint(over.X, over.Y))
            : null;
        _cursor.Visible = ground is not null;
        if (ground is not null)
        {
            WriteCursor(world);
            _cursor.Position = _pointer!.Value + new Vector2(CursorOffsetPx, CursorOffsetPx);
        }

        DrawGhost(world, ground);
    }

    private void WriteCursor(TerrainToolSetup world)
    {
        var now = (world.Trench.WidthMm, world.Trench.Depth);
        if (_written == now)
        {
            return;
        }

        _written = now;
        var width = new Quantity((decimal)now.WidthMm / MillimetresPerMetre, MetreSymbol, WidthDecimals);
        var depth = new Quantity((decimal)now.Depth / Elevation.UnitsPerMetre, MetreSymbol, DepthDecimals);
        _cursor.Text = $"{world.Quantities.Format(width)} · {world.Quantities.Format(depth)}";
    }

    private void DrawGhost(TerrainToolSetup world, System.Numerics.Vector3? ground)
    {
        (int Version, Mm2 Cursor)? wanted = ground is { } point && world.Plan.CurrentStroke.Count > 0
            ? (world.Plan.Version, new Mm2(
                (int)MathF.Round(point.X * MillimetresPerMetre), (int)MathF.Round(point.Z * MillimetresPerMetre)))
            : null;
        if (wanted == _drawnGhost)
        {
            return;
        }

        _drawnGhost = wanted;
        var pieces = wanted is { } ghost
            ? _marks.Ghost(PlanOf(world.Trench, [world.Plan.CurrentPlanStroke!]), ghost.Cursor)
            : PlanPieceSet.Empty;
        _ghostDrawing.Redraw([], pieces, ghost: true);
    }

    private System.Numerics.Vector3? GroundUnder(ScreenPoint point)
    {
        var (camera, screen) = (_world!.Camera, new Vector2(point.X, point.Y));
        var origin = camera.ProjectRayOrigin(screen);
        var direction = camera.ProjectRayNormal(screen);
        var ray = new CameraRay(
            new System.Numerics.Vector3(origin.X, origin.Y, origin.Z),
            new System.Numerics.Vector3(direction.X, direction.Y, direction.Z));
        return _world.Picker.PointUnder(ray, _world.ReachM);
    }

    private void OnPointerLeft() => _pointer = null;

    private void OnPointerMoved(ScreenPoint point) => _pointer = new Vector2(point.X, point.Y);

    // Depth and width have no condition of their own: what resolves can act.
    private sealed class AlwaysMet : IActionConditions
    {
        public bool IsMet(string action) => true;
    }
}
