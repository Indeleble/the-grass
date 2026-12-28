using System;
using Godot;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The terrain tool in the valley while it excavates, fills or raises a wall (stories 088c, 089b and 088d3b1): forwards the click and the Enter
/// key to <see cref="RoadToolInput"/>, the key that cancels the last order to <see cref="TerrainToolFeed.Cancel"/> and
/// its other keys to <see cref="TerrainToolKeys"/>, draws what
/// <see cref="TrenchSight"/> and <see cref="WallSight"/> give (also with another tool open, story 096) and, while the
/// terrain tool rules the panel, writes the state of its plan in it. No rules here.
/// </summary>
public partial class TerrainToolNode : Node3D
{
    // Technical values: the ids of behaviour of the actions, which input gives each is data.
    private const string CancelOrderAction = "cancel_last_order";
    private const string WidthWheelAction = "stroke_width_wheel";
    private const string WheelInput = "mouse_wheel";

    private PlanDrawing _drawing = null!;
    private QueuedPlanMarks _queued = null!;
    private long _drawnQueue;
    private int _planVersion;
    private TrenchOverlay _overlay = null!;
    private WallPlanDrawing _walls = null!;
    private GodotInputAdapter _keys = null!;
    private TerrainToolSetup? _world;
    private RoadToolInput _input = null!;
    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;
    private float _wheelSteps;
    private bool _ruledPanel;
    private LanguageSubscription? _language;

    public override void _Ready()
    {
        _drawing = new PlanDrawing();
        AddChild(_drawing);
        _overlay = new TrenchOverlay();
        AddChild(_overlay);
        _walls = new WallPlanDrawing();
        AddChild(_walls);
        _queued = new QueuedPlanMarks();
        AddChild(_queued);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>Enter confirms only through it, so that with a dialog open it accepts that instead of the plan.</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the terrain tool.</summary>
    public void Attach(TerrainToolSetup world)
    {
        _world = world;
        var catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _language = new LanguageSubscription(catalogue, () =>
        {
            world.Sight.Refresh();
            _queued.Retext();
            _overlay.Retext();
        });
        _queued.Attach(world.Ground, catalogue, world.Look, world.TextLook, world.SampleStepM);
        var drawing = new PlanDrawingSetup(world.Ground, world.SampleStepM, catalogue, world.Worker, world.Look)
        {
            FillsBlendOnce = true,
        };
        _drawing.Attach(drawing);
        _overlay.Attach(drawing, world.TextLook);
        _walls.Attach(world.Ground, world.Look);
        _input = new RoadToolInput(
            world.Selector, world.Plan, GroundUnder,
            target: new DrawingTarget(ToolKind.Terrain, [SubTool.Excavate, SubTool.Fill, SubTool.Wall]));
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
            world.Walls.ShowResult(world.Feed.Result);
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

        // The ghost first, so that it and what it takes the place of are asked for in the same frame. Their meshes are
        // collected apart and may arrive in different ones.
        FollowCursor(_world);
        DrawPlan(_world);
        DrawWall(_world);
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
        if (_keys.TextFieldHasFocus || !TryResolve(press, InputGesture.Press, out var action))
        {
            return;
        }

        // The order is cancelled whatever the sub-tool; the other keys only change what a sub-tool has.
        if (action == CancelOrderAction)
        {
            _world!.Feed.Cancel();
        }
        else
        {
            _world!.Keys.Apply(action);
        }
    }

    // A wheel notch is one step; the fractions of a touchpad add up to one.
    private void OnWheelTurned(float steps, KeyModifiers modifiers, ScreenPoint point)
    {
        var press = new KeyPress(WheelInput, WheelInput, modifiers);
        // With nothing to widen the notches are not saved up for later.
        if (!_world!.Keys.Listens || !TryResolve(press, InputGesture.Wheel, out var action) || action != WidthWheelAction)
        {
            return;
        }

        _wheelSteps += steps;
        while (MathF.Abs(_wheelSteps) >= 1)
        {
            _world!.Keys.Apply(_wheelSteps > 0 ? TerrainToolKeys.WidthUp : TerrainToolKeys.WidthDown);
            _wheelSteps -= MathF.Sign(_wheelSteps);
        }
    }

    private bool TryResolve(KeyPress press, InputGesture gesture, out string action)
    {
        action = string.Empty;
        return !_world!.Dialog.IsOpen
            && _world.Resolver.TryResolve(_world.Selector.ActiveProfile, press, gesture, Unconditioned.Instance, out action);
    }

    private void DrawPlan(TerrainToolSetup world)
    {
        if (world.Sight.TakeDrawing() is not { } drawing)
        {
            return;
        }

        _drawing.Redraw([.. drawing.Marks], drawing.Pieces, ghost: false, drawing.IsPending);
        _overlay.ShowWarnings(drawing.Warnings);
    }

    private void DrawWall(TerrainToolSetup world)
    {
        if (world.Walls.TakeDrawing() is { } elevation)
        {
            _walls.Draw(elevation);
        }
    }

    // The label and the ghost follow the cursor while it is over the ground, not over the interface.
    private void FollowCursor(TerrainToolSetup world)
    {
        var ground = world.Keys.Listens && _pointer is { } over && GetViewport().GuiGetHoveredControl() is null
            ? GroundUnder(new ScreenPoint(over.X, over.Y))
            : null;
        if (ground is { } under && world.Sight.CursorText(under) is { } text)
        {
            _overlay.ShowLabel(text, _pointer!.Value);
        }
        else
        {
            _overlay.HideLabel();
        }

        if (world.Sight.TakeGhost(ground) is { } ghost)
        {
            _overlay.DrawGhost(ghost);
        }

        if (world.Walls.TakeGhost(ground) is { } wallGhost)
        {
            _walls.DrawGhost(wallGhost);
        }
    }

    private System.Numerics.Vector3? GroundUnder(ScreenPoint point) =>
        CursorGround.Under(_world!.Camera, _world.Picker, _world.ReachM, point);

    private void OnPointerLeft() => _pointer = null;

    private void OnPointerMoved(ScreenPoint point) => _pointer = new Vector2(point.X, point.Y);
}
