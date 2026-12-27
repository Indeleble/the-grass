using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The terrain tool in the valley while it excavates (story 088c): forwards the click and the Enter key to
/// <see cref="RoadToolInput"/>, changes the depth and the width with their keys, draws what <see cref="TrenchSight"/>
/// gives and, while the terrain tool rules the panel, writes the state of its plan in it. No rules here.
/// </summary>
public partial class TerrainToolNode : Node3D
{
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
    private QueuedPlanMarks _queued = null!;
    private long _drawnQueue;
    private int _planVersion;
    private Label _cursor = null!;
    private GodotInputAdapter _keys = null!;
    private TerrainToolSetup? _world;
    private RoadToolInput _input = null!;
    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;
    private float _wheelSteps;
    private string? _written;
    private bool _ruledPanel;
    private LanguageSubscription? _language;

    public override void _Ready()
    {
        _drawing = new PlanDrawing();
        AddChild(_drawing);
        _ghostDrawing = new PlanDrawing();
        AddChild(_ghostDrawing);
        _queued = new QueuedPlanMarks();
        AddChild(_queued);
        var layer = new CanvasLayer();
        AddChild(layer);
        _cursor = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _cursor.AddThemeColorOverride("font_outline_color", Colors.Black);
        layer.AddChild(_cursor);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>Enter confirms only through it, so that with a dialog open it accepts that instead of the plan.</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the terrain tool.</summary>
    public void Attach(TerrainToolSetup world)
    {
        _world = world;
        _cursor.AddThemeConstantOverride("outline_size", world.TextLook.CursorOutlinePx);
        var catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _language = new LanguageSubscription(catalogue, () =>
        {
            world.Sight.Refresh();
            _queued.Retext();
            _written = null;
        });
        _queued.Attach(world.Ground, catalogue, world.Look, world.TextLook, world.SampleStepM);
        _drawing.Attach(new PlanDrawingSetup(world.Ground, world.SampleStepM, catalogue, world.Worker, world.Look));
        _ghostDrawing.Attach(new PlanDrawingSetup(world.Ground, world.SampleStepM, catalogue, world.Worker, world.Look));
        _input = new RoadToolInput(
            world.Selector, world.Plan, GroundUnder, target: new DrawingTarget(ToolKind.Terrain, [SubTool.Excavate]));
        _input.ConfirmRequested += world.Feed.Confirm;
        // The feed ignores them while its tool is closed, as that of the roads does.
        world.Panel.UndoPressed += world.Feed.Undo;
        world.Panel.RedoPressed += world.Feed.Redo;
        world.Panel.DiscardConfirmed += world.Feed.Discard;
        world.Panel.ConfirmPressed += world.Feed.Confirm;
        world.Panel.CancelOrderPressed += world.Feed.Cancel;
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

        // The mark of the queue does not depend on which tool is open (story 117).
        if (world.Feed.QueuedVersion != _drawnQueue)
        {
            _drawnQueue = world.Feed.QueuedVersion;
            _queued.Draw(world.Feed.QueuedAxes());
        }

        // Written on getting the turn too, although nothing changed. On losing it the panel is emptied, unless the
        // roads have it: they have already written theirs in this frame.
        if ((open && (changed || !_ruledPanel))
            || (!open && _ruledPanel && world.Selector.Active != ToolKind.Roads))
        {
            var state = ActivePanelSource.Of(world.Selector.Active, roads: null, StateOf(world.Feed)).State;
            world.Panel.SetPlanState(Shown(state) with { CanCancel = world.Feed.CanCancel });
        }

        _ruledPanel = open;
        DropStaleDiscard(world, open);
    }

    // What the player was asked about discarding is not what would be discarded now: a turned down plan came back.
    // The version is noted also while closed, so that opening the tool later closes nothing.
    private void DropStaleDiscard(TerrainToolSetup world, bool open)
    {
        if (world.Plan.Version == _planVersion)
        {
            return;
        }

        _planVersion = world.Plan.Version;

        // The dialog is shared: while another tool rules, the question on it is that tool's.
        if (open)
        {
            world.Panel.CloseDiscard();
        }
    }

    public override void _ExitTree()
    {
        if (_world is null)
        {
            return;
        }

        _language?.Dispose();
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
            // It keeps its size on screen: the trench is traced from high up, where a size in metres could not be read.
            var created = new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                FixedSize = true,
                PixelSize = (float)world.TextLook.WarningPixelSizeRatio,
                FontSize = world.TextLook.WarningFontSizePx,
                OutlineSize = world.TextLook.WarningOutlinePx,
            };
            AddChild(created);
            _warnings.Add(created);
        }

        var at = warning.Metres;
        var label = _warnings[index];
        label.Text = warning.Text;
        label.GlobalPosition = new Vector3(
            at.X, world.Ground.HeightAt(new WorldPoint(at.X, at.Y)) + (float)world.TextLook.WarningLiftM, at.Y);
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

            _cursor.Position = _pointer!.Value + (Vector2.One * world.TextLook.CursorOffsetPx);
        }

        if (world.Sight.TakeGhost(ground) is { } ghost)
        {
            _ghostDrawing.Redraw([], ghost, ghost: true);
        }
    }

    private System.Numerics.Vector3? GroundUnder(ScreenPoint point) =>
        CursorGround.Under(_world!.Camera, _world.Picker, _world.ReachM, point);

    private void OnPointerLeft() => _pointer = null;

    private void OnPointerMoved(ScreenPoint point) => _pointer = new Vector2(point.X, point.Y);

    // Depth and width have no condition of their own: what resolves can act.
    private sealed class AlwaysMet : IActionConditions
    {
        public bool IsMet(string action) => true;
    }
}
