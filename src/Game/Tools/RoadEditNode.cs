using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Tools;

/// <summary>What the Edit node needs of the valley.</summary>
/// <param name="Input">What the click, the cursor and the keys do.</param>
/// <param name="Sight">What is selected and under the cursor, and what is drawn of it.</param>
/// <param name="Edit">What is marked to be erased.</param>
/// <param name="Plan">The strokes of the roads tool.</param>
/// <param name="Network">The network of the last publication the valley took; null before the first.</param>
/// <param name="Resolver">Resolves the delete key with the profile of the active sub-tool.</param>
/// <param name="Ground">The relief the roads rest on.</param>
/// <param name="Pieces">Gives the pieces of what is drawn.</param>
/// <param name="SampleStepM">The longest edge of the triangles of the drawing, so they follow the relief.</param>
/// <param name="Look">How what the tools draw looks, as data/ says.</param>
/// <param name="TextLook">How a text next to the cursor looks, as data/ says.</param>
public sealed record RoadEditSetup(
    RoadEditInput Input,
    RoadEditSight Sight,
    RoadEditController Edit,
    ToolSelector Selector,
    ToolPlan Plan,
    Func<PublishedRoadNetwork?> Network,
    ActionResolver Resolver,
    TerrainHeightSampler Ground,
    RoadShapePieces Pieces,
    float SampleStepM,
    PlanViewParameters Look,
    TrenchViewParameters TextLook);

/// <summary>
/// The roads tool in Edit in the valley (story 141): forwards the click, the delete key and Enter to
/// <see cref="RoadEditInput"/>, draws what <see cref="RoadEditSight"/> gives and says next to the cursor why something
/// could not be done, also when it is Draw that refuses. No rules here.
/// </summary>
public partial class RoadEditNode : Node3D
{
    // Technical value: the id of behaviour of the action, which key gives it is data.
    private const string DeleteAction = "edit_delete";

    // Written here so that the texts test checks that each one exists.
    private static readonly Dictionary<string, TextKey> ReasonKeys = new()
    {
        [RoadEditReasons.TwoBranchNode] = new("tools.edit.two_branch_node"),
        [RoadEditReasons.WholeRoad] = new("tools.edit.whole_road"),
        [RoadEditReasons.NotErasable] = new("tools.edit.not_erasable"),
        [RoadEditReasons.PendingStrokes] = new("tools.edit.pending_strokes"),
        [RoadEditReasons.MarksPending] = new("tools.edit.marks_pending"),
        [RoadEditReasons.NothingThere] = new("tools.edit.nothing_there"),
    };

    private readonly AlwaysMet _conditions = new();
    private RoadEditMarksDrawing _drawing = null!;
    private Label _reason = null!;
    private GodotInputAdapter _keys = null!;
    private ITextCatalogue _catalogue = null!;
    private RoadEditSetup? _world;
    private LanguageSubscription? _language;
    private bool _languageChanged;

    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;

    // The reason said and what it was said of; none while nothing is said.
    private (TextKey Text, Circumstances Of)? _said;

    public override void _Ready()
    {
        _drawing = new RoadEditMarksDrawing();
        AddChild(_drawing);
        var layer = new CanvasLayer();
        AddChild(layer);
        _reason = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _reason.AddThemeColorOverride("font_outline_color", Colors.Black);
        layer.AddChild(_reason);
        _keys = GetNode<GodotInputAdapter>("../Input");
    }

    /// <summary>While its dialog is open neither Enter nor the delete key reach the roads (rule 15).</summary>
    public DialogInputGuard? DialogGuard { get; set; }

    /// <summary>Enter asks to confirm what is marked; nothing is sent from here.</summary>
    public event Action? ConfirmRequested;

    /// <summary>Starts working once the game exists.</summary>
    public void Attach(RoadEditSetup world)
    {
        _world = world;
        _catalogue = GetNode<GameTexts>("/root/Texts").Catalogue;
        _language = new LanguageSubscription(_catalogue, () => _languageChanged = true);
        _reason.AddThemeConstantOverride("outline_size", world.TextLook.CursorOutlinePx);
        _drawing.Attach(new RoadEditDrawingSetup(world.Ground, world.Pieces, world.SampleStepM, world.Look, _catalogue));
        world.Input.Refused += Say;
        world.Input.ConfirmRequested += () => ConfirmRequested?.Invoke();
        _keys.KeyPressed += OnKeyPressed;
        _keys.PointerLeft += OnPointerLeft;
        _keys.PointerMoved += OnPointerMoved;
    }

    public override void _ExitTree()
    {
        if (_world is null)
        {
            return;
        }

        _language?.Dispose();
        _keys.KeyPressed -= OnKeyPressed;
        _keys.PointerLeft -= OnPointerLeft;
        _keys.PointerMoved -= OnPointerMoved;
    }

    /// <summary>Called every frame, after the valley took the publications, with any tool or none: what is marked and
    /// what is in the queue outlive Edit.</summary>
    public void Frame()
    {
        if (_world is not { } world)
        {
            return;
        }

        if (world.Network() is { } network)
        {
            world.Sight.Take(network);
        }

        world.Input.Hover(Cursor);
        _drawing.Show(world.Sight.Drawing, world.Selector.Active);
        if (_languageChanged)
        {
            _languageChanged = false;
            _drawing.Retext();
            WriteReason();
        }

        FollowCursor(world);
    }

    /// <summary>Says a reason next to the cursor, until what it was said of changes.</summary>
    /// <param name="reason">One of <see cref="RoadEditReasons"/>.</param>
    public void Say(string reason)
    {
        _said = (ReasonKeys[reason], CircumstancesOf(_world!));
        WriteReason();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_world is not { } world)
        {
            return;
        }

        var used = @event switch
        {
            InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click =>
                world.Input.Click(new ScreenPoint(click.Position.X, click.Position.Y)),
            InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Enter or Key.KpEnter }
                when !_keys.TextFieldHasFocus => DialogGuard?.Confirm(world.Input.Confirm) ?? world.Input.Confirm(),
            _ => false,
        };
        if (used)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    // The cursor over the interface or out of the window is over no ground.
    private ScreenPoint? Cursor => _pointer is { } over && GetViewport().GuiGetHoveredControl() is null
        ? new ScreenPoint(over.X, over.Y)
        : null;

    // What a reason speaks of: with something selected, that; with nothing, what is under the cursor.
    private static Circumstances CircumstancesOf(RoadEditSetup world) => new(
        world.Selector.ActiveSubTool,
        world.Plan.Version,
        world.Edit.Marked,
        world.Sight.Selected,
        world.Sight.Selected.Kind == RoadSelectionKind.None ? world.Sight.Highlighted : default);

    private void OnKeyPressed(KeyPress press)
    {
        if (!_keys.TextFieldHasFocus
            && DialogGuard?.Delivers(down: true) != false
            && _world!.Resolver.TryResolve(
                _world.Selector.ActiveProfile, press, InputGesture.Press, _conditions, out var action)
            && action == DeleteAction)
        {
            _world.Input.Delete(Cursor);
        }
    }

    private void OnPointerLeft() => _pointer = null;

    private void OnPointerMoved(ScreenPoint point) => _pointer = new Vector2(point.X, point.Y);

    private void WriteReason()
    {
        if (_said is { } said)
        {
            _reason.Text = _catalogue.Text(said.Text);
        }
    }

    // Kept whole inside the window: the reasons are long.
    private void FollowCursor(RoadEditSetup world)
    {
        if (_said is { } said && said.Of != CircumstancesOf(world))
        {
            _said = null;
        }

        _reason.Visible = _said is not null && _pointer is not null;
        if (_reason.Visible)
        {
            _reason.Size = _reason.GetMinimumSize();
            var room = GetViewport().GetVisibleRect().Size - _reason.Size;
            _reason.Position = (_pointer!.Value + (Vector2.One * world.TextLook.CursorOffsetPx)).Min(room).Max(Vector2.Zero);
        }
    }

    // The lists of the controller are new ones whenever they change, so they are compared by reference.
    private readonly record struct Circumstances(
        SubTool? SubTool, int PlanVersion, IReadOnlyList<long> Marked, RoadSelection Selected, RoadSelection UnderCursor);

    // Deleting has no condition of its own: with nothing to delete, it says so.
    private sealed class AlwaysMet : IActionConditions
    {
        public bool IsMet(string action) => true;
    }
}
