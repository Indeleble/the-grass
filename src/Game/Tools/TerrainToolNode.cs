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

namespace TheGrass.Game.Tools;

/// <summary>What the terrain tool node needs of the valley.</summary>
/// <param name="Camera">The camera whose rays the cursor is cast through.</param>
/// <param name="Picker">Finds the ground under a ray.</param>
/// <param name="ReachM">How far along the ray the ground is looked for.</param>
/// <param name="Selector">Says whether the terrain tool is the active one, and with which sub-tool.</param>
/// <param name="Plan">The plan of the terrain tool.</param>
/// <param name="Trench">The width and depth of the next trench.</param>
/// <param name="Sight">What is shown of the trench.</param>
/// <param name="Ground">The relief the plan is drawn on.</param>
/// <param name="SampleStepM">The longest edge of the triangles of the plan, so they follow the relief.</param>
/// <param name="Worker">Where the triangles of the plan are worked out: the worker of the valley.</param>
/// <param name="Resolver">Resolves the keys of depth and width with the profile of the active sub-tool.</param>
/// <param name="Dialog">While it is open no key changes the trench (camera and controls, rule 15).</param>
/// <param name="Feed">Carries the plan to its evaluation and its confirmation.</param>
/// <param name="Panel">The panel of the tools, shared with the roads.</param>
public sealed record TerrainToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    TrenchOptions Trench,
    TrenchSight Sight,
    TerrainHeightSampler Ground,
    float SampleStepM,
    PreviewWorker Worker,
    ActionResolver Resolver,
    IModalDialog Dialog,
    TerrainToolFeed Feed,
    ToolPanel Panel,
    PlanViewParameters Look);

/// <summary>
/// The terrain tool in the valley while it excavates (story 088c): forwards the click and the Enter key to
/// <see cref="RoadToolInput"/>, changes the depth and the width with their keys, draws what <see cref="TrenchSight"/>
/// gives and, while the terrain tool rules the panel, writes the state of its plan in it. No rules here.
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

    private readonly AlwaysMet _conditions = new();
    private readonly List<Label3D> _warnings = [];
    private PlanDrawing _drawing = null!;
    private PlanDrawing _ghostDrawing = null!;
    private Label _cursor = null!;
    private GodotInputAdapter _keys = null!;
    private TerrainToolSetup? _world;
    private RoadToolInput _input = null!;
    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;
    private float _wheelSteps;
    private string? _written;
    private bool _ruledPanel;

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

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the terrain tool.</summary>
    public void Attach(TerrainToolSetup world)
    {
        _world = world;
        var catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        catalogue.LanguageChanged += () =>
        {
            world.Sight.Refresh();
            _written = null;
        };
        _drawing.Attach(world.Ground, world.SampleStepM, catalogue, world.Worker, world.Look);
        _ghostDrawing.Attach(world.Ground, world.SampleStepM, catalogue, world.Worker, world.Look);
        _input = new RoadToolInput(
            world.Selector, world.Plan, GroundUnder, target: new DrawingTarget(ToolKind.Terrain, [SubTool.Excavate]));
        _input.ConfirmRequested += world.Feed.Confirm;
        // The feed ignores them while its tool is closed, as that of the roads does.
        world.Panel.UndoPressed += world.Feed.Undo;
        world.Panel.RedoPressed += world.Feed.Redo;
        world.Panel.DiscardConfirmed += world.Feed.Discard;
        world.Panel.ConfirmPressed += world.Feed.Confirm;
        _keys.KeyPressed += OnKeyPressed;
        _keys.WheelTurned += OnWheelTurned;
        _keys.PointerLeft += OnPointerLeft;
        _keys.PointerMoved += OnPointerMoved;
    }

    /// <summary>
    /// Called every frame, after that of the roads so that it writes over their farewell; it builds nothing while
    /// nothing changes.
    /// </summary>
    public void Frame()
    {
        if (_world is not { } world)
        {
            return;
        }

        var open = world.Selector.Active == ToolKind.Terrain;
        var changed = world.Feed.Frame(open);
        if (changed)
        {
            world.Sight.ShowResult(world.Feed.Result);
        }

        // Written on getting the turn too, although nothing changed. On losing it the panel is emptied, unless the
        // roads have it: they have already written theirs in this frame.
        if ((open && (changed || !_ruledPanel))
            || (!open && _ruledPanel && world.Selector.Active != ToolKind.Roads))
        {
            var state = ActivePanelSource.Of(world.Selector.Active, roads: null, StateOf(world.Feed)).State;
            world.Panel.SetPlanState(Shown(state));
        }

        _ruledPanel = open;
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

    private static PanelPlanState StateOf(TerrainToolFeed feed) =>
        new(feed.Summary, feed.IsCalculating, feed.HasPlan, feed.CanUndo, feed.CanRedo)
        {
            Queued = feed.Queued.Count,
            Outcome = feed.Status,
        };

    private static ToolPanelState Shown(PanelPlanState state) =>
        new(state.Summary, state.IsCalculating, state.HasPlan, state.CanUndo, state.CanRedo)
        {
            Queued = state.Queued,
            Outcome = state.Outcome,
        };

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

    private void DrawPlan(TerrainToolSetup world)
    {
        if (world.Sight.TakeDrawing() is not { } drawing)
        {
            return;
        }

        _drawing.Redraw([.. drawing.Marks], drawing.Pieces, ghost: false);
        for (var index = 0; index < drawing.Warnings.Count; index++)
        {
            ShowWarning(world, index, drawing.Warnings[index]);
        }

        for (var index = drawing.Warnings.Count; index < _warnings.Count; index++)
        {
            _warnings[index].Visible = false;
        }
    }

    private void ShowWarning(TerrainToolSetup world, int index, TrenchWarning warning)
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

        var at = warning.Metres;
        var label = _warnings[index];
        label.Text = warning.Text;
        label.GlobalPosition = new Vector3(
            at.X, world.Ground.HeightAt(new WorldPoint(at.X, at.Y)) + WarningLiftM, at.Y);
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
            var size = world.Sight.SizeText;
            if (!ReferenceEquals(size, _written))
            {
                _written = size;
                _cursor.Text = size;
            }

            _cursor.Position = _pointer!.Value + new Vector2(CursorOffsetPx, CursorOffsetPx);
        }

        if (world.Sight.TakeGhost(ground) is { } ghost)
        {
            _ghostDrawing.Redraw([], ghost, ghost: true);
        }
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
