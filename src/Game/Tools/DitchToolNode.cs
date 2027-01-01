using System;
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

/// <summary>What the ditch tool node needs of the valley.</summary>
/// <param name="Camera">The camera whose rays the cursor is cast through.</param>
/// <param name="Picker">Finds the ground under a ray.</param>
/// <param name="ReachM">How far along the ray the ground is looked for.</param>
/// <param name="Selector">Says whether the ditch tool is the active one.</param>
/// <param name="Plan">The plan of the ditch tool.</param>
/// <param name="Feed">Carries the plan to its evaluation and its confirmation.</param>
/// <param name="Panel">The panel of the tools, shared with the others.</param>
/// <param name="Ground">The relief the plan is drawn on.</param>
/// <param name="SampleStepM">The longest edge of the triangles of the plan, so they follow the relief.</param>
/// <param name="Worker">Where the triangles of the plan are worked out: the worker of the valley.</param>
/// <param name="Look">How the plan looks, as data/ says.</param>
/// <param name="Sight">What is shown of the plan.</param>
/// <param name="TextLook">How the texts on screen look, as data/ says.</param>
/// <param name="FlyTo">Flies the camera to a point of the map, in metres.</param>
/// <param name="Curves">The limits of the curves of a ditch and the map they may not leave.</param>
/// <param name="Resolver">Resolves the keys of the curves with the profile of the active sub-tool.</param>
public sealed record DitchToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    DitchToolFeed Feed,
    ToolPanel Panel,
    TerrainHeightSampler Ground,
    float SampleStepM,
    PreviewWorker Worker,
    PlanViewParameters Look,
    DitchSight Sight,
    TrenchViewParameters TextLook,
    Action<double, double> FlyTo,
    RoadCurves Curves,
    ActionResolver Resolver);

/// <summary>
/// The ditch tool in the valley (story obras-hidraulicas 016a): forwards the click, the Enter key and the keys of the
/// curves to <see cref="RoadToolInput"/>, draws the plan and the ghost <see cref="DitchSight"/> gives and the marks of its queue (also with
/// another tool open) and, while the ditch tool is open, writes the state of its plan in the panel and the size of the
/// next ditch next to the cursor. It runs its own frame, after that of the valley, which is its parent. No rules
/// here.
/// </summary>
public partial class DitchToolNode : Node3D
{
    private PlanDrawing _drawing = null!;
    private QueuedPlanMarks _queued = null!;
    private long _drawnQueue;
    // Its label and its ghost are used: the warnings are those of the terrain.
    private TrenchOverlay _overlay = null!;
    private ProblemView _problem = null!;
    private GodotInputAdapter _keys = null!;
    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;
    private LanguageSubscription? _language;
    private DitchToolSetup? _world;
    private RoadToolInput _input = null!;
    private int _planVersion;
    private bool _ruledPanel;

    public override void _Ready()
    {
        _drawing = new PlanDrawing();
        AddChild(_drawing);
        _queued = new QueuedPlanMarks();
        AddChild(_queued);
        _overlay = new TrenchOverlay();
        AddChild(_overlay);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>Enter confirms only through it, so that with a dialog open it accepts that instead of the plan.</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>Starts working once the game exists. The plan is the one the selector keeps for the ditch tool.</summary>
    public void Attach(DitchToolSetup world)
    {
        _world = world;
        var catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        var drawing = new PlanDrawingSetup(world.Ground, world.SampleStepM, catalogue, world.Worker, world.Look)
        {
            FillsBlendOnce = true,
        };
        _drawing.Attach(drawing);
        _overlay.Attach(drawing, world.TextLook);
        _queued.Attach(world.Ground, catalogue, world.Look, world.TextLook, world.SampleStepM);
        _problem = new ProblemView(world.FlyTo);
        _language = new LanguageSubscription(catalogue, () =>
        {
            world.Sight.Refresh();
            _queued.Retext();
            _overlay.Retext();
        });
        _keys.PointerMoved += OnPointerMoved;
        _keys.PointerLeft += OnPointerLeft;
        _input = new RoadToolInput(
            world.Selector, world.Plan, GroundUnder, target: new DrawingTarget(ToolKind.Ditches, [SubTool.Ditch]),
            curve: world.Curves.Limits)
        {
            Area = world.Curves.Area,
        };
        world.Feed.PartsTo = _input.PartsTo;
        _keys.KeyPressed += OnKeyPressed;
        _input.ConfirmRequested += world.Feed.Confirm;
        // The feed ignores them while its tool is closed, as those of the other tools do.
        world.Panel.UndoPressed += world.Feed.Undo;
        world.Panel.RedoPressed += world.Feed.Redo;
        world.Panel.DiscardConfirmed += world.Feed.Discard;
        world.Panel.ConfirmPressed += world.Feed.Confirm;
    }

    public override void _Process(double delta)
    {
        if (_world is not { } world)
        {
            return;
        }

        var active = world.Selector.Active;
        var open = active == ToolKind.Ditches;
        var over = PointerOverGround;
        PointFeed(world, open ? over : null);
        var changed = world.Feed.Frame(active);

        // Written on getting the turn too, although nothing changed. On losing it the panel is emptied, unless another
        // tool is open: it has already written its own in this frame.
        if ((open && (changed || !_ruledPanel)) || (_ruledPanel && active is null))
        {
            world.Panel.SetPlanState(Shown(world.Feed.State));
        }

        _ruledPanel = open;
        DropStaleDiscard(world, open);
        _problem.Frame(world.Feed.Outcome);
        // The mark of the queue does not depend on which tool is open.
        if (world.Feed.QueuedVersion != _drawnQueue)
        {
            _drawnQueue = world.Feed.QueuedVersion;
            _queued.Draw(world.Feed.QueuedAxes());
        }

        DrawWhatChanged(world);
        WriteAtCursor(world, over);
    }

    public override void _ExitTree()
    {
        if (_world is null)
        {
            return;
        }

        _language?.Dispose();
        _keys.PointerMoved -= OnPointerMoved;
        _keys.PointerLeft -= OnPointerLeft;
        _keys.KeyPressed -= OnKeyPressed;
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

    // What the player was asked about discarding is not what would be discarded now: a turned down plan came back.
    // The dialog is shared: while another tool rules, the question on it is that tool's.
    private void DropStaleDiscard(DitchToolSetup world, bool open)
    {
        if (world.Plan.Version == _planVersion)
        {
            return;
        }

        _planVersion = world.Plan.Version;
        if (open)
        {
            world.Panel.CloseDiscard();
        }
    }

    private void PointFeed(DitchToolSetup world, Vector2? pointer) =>
        world.Feed.PointAt(pointer is { } over ? GroundUnder(new ScreenPoint(over.X, over.Y)) : null);

    private void DrawWhatChanged(DitchToolSetup world)
    {
        if (world.Sight.TakeDrawing() is { } drawing)
        {
            _drawing.Redraw(drawing.Marks, drawing.Pieces, ghost: false, drawing.IsPending);
        }

        if (world.Sight.TakeGhost() is { } ghost)
        {
            _overlay.DrawGhost(ghost);
        }
    }

    // A text field with the keyboard keeps its keys (camera and controls, rule 15).
    private void OnKeyPressed(KeyPress press)
    {
        if (!_keys.TextFieldHasFocus && DialogGuard?.Delivers(down: true) != false)
        {
            _input.KeyPressed(press, _world!.Resolver);
        }
    }

    // Null off the window or over the interface.
    private Vector2? PointerOverGround => GetViewport().GuiGetHoveredControl() is null ? _pointer : null;

    private void WriteAtCursor(DitchToolSetup world, Vector2? pointer)
    {
        // With a gesture armed its text takes the place of the size: the valley writes it beside the cursor, as for the
        // roads.
        if (pointer is { } over && _input.CursorHint is null && world.Sight.CursorText is { } text)
        {
            _overlay.ShowLabel(text, over);
        }
        else
        {
            _overlay.HideLabel();
        }
    }

    private void OnPointerLeft() => _pointer = null;

    private void OnPointerMoved(ScreenPoint point) => _pointer = new Vector2(point.X, point.Y);

    private static ToolPanelState Shown(PanelPlanState state) =>
        new(state.Summary, state.IsCalculating, state.HasPlan, state.CanUndo, state.CanRedo)
        {
            Queued = state.Queued,
            Outcome = state.Outcome,
        };

    private System.Numerics.Vector3? GroundUnder(ScreenPoint point) =>
        CursorGround.Under(_world!.Camera, _world.Picker, _world.ReachM, point);
}
