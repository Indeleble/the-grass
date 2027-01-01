using System;
using System.Collections.Generic;
using System.Linq;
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
/// <param name="Reason">What is said next to the cursor, and until when.</param>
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
    RoadEditReason Reason,
    ToolSelector Selector,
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
/// could not be done, also when it is Draw that refuses; with nothing refused, what the armed gesture of a curve waits
/// for, with the cursor in the shape of a cross (story 048b, rule 2c). No rules here.
/// </summary>
public partial class RoadEditNode : Node3D
{
    // Technical value: the id of behaviour of the action, which key gives it is data.
    private const string DeleteAction = "edit_delete";

    // Technical value: over the interface, which has the layers up to the default one of the engine: the panel hid the
    // end of a long reason.
    private const int ReasonLayer = 2;

    // Written here so that the texts test checks that each one exists.
    private static readonly Dictionary<string, TextKey> ReasonKeys = new()
    {
        [RoadEditReasons.TwoBranchNode] = new("tools.edit.two_branch_node"),
        [RoadEditReasons.WholeRoad] = new("tools.edit.whole_road"),
        [RoadEditReasons.NotErasable] = new("tools.edit.not_erasable"),
        [RoadEditReasons.PendingStrokes] = new("tools.edit.pending_strokes"),
        [RoadEditReasons.MarksPending] = new("tools.edit.marks_pending"),
        [RoadEditReasons.NothingThere] = new("tools.edit.nothing_there"),
        [RoadEditReasons.WallQueued] = new("tools.mark.queued"),
    };

    private RoadEditMarksDrawing _drawing = null!;
    private Label _reason = null!;
    private GodotInputAdapter _keys = null!;
    private ITextCatalogue _catalogue = null!;

    // Draws the magnet, whose announcement the text of a gesture must not cover.
    private RoadToolNode _draw = null!;
    private RoadEditSetup? _world;
    private LanguageSubscription? _language;
    private bool _languageChanged;

    // Null before the first movement and while the pointer is out of the window.
    private Vector2? _pointer;

    // The text written in the label; none while nothing is said.
    private TextKey? _written;

    // Whether the cursor has the shape of an armed gesture.
    private bool _crossShown;

    public override void _Ready()
    {
        _drawing = new RoadEditMarksDrawing();
        AddChild(_drawing);
        var layer = new CanvasLayer { Layer = ReasonLayer };
        AddChild(layer);
        _reason = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _reason.AddThemeColorOverride("font_outline_color", Colors.Black);
        layer.AddChild(_reason);
        _keys = GetNode<GodotInputAdapter>("../Input");
        _draw = GetParent().GetChildren().OfType<RoadToolNode>().Single();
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
        _reason.AddThemeStyleboxOverride("normal", BackingOf(world.TextLook.CursorOutlinePx));
        _drawing.Attach(new RoadEditDrawingSetup(world.Ground, world.Pieces, world.SampleStepM, world.Look, _catalogue));
        world.Input.Refused += Say;
        world.Input.ConfirmRequested += () => ConfirmRequested?.Invoke();
        _keys.KeyPressed += OnKeyPressed;
        _keys.PointerLeft += OnPointerLeft;
        _keys.PointerMoved += OnPointerMoved;
    }

    public override void _ExitTree()
    {
        ShowCross(false);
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
            _written = null;
        }

        var hint = world.Selector.PlanModes?.CursorHint;
        ShowCross(hint is not null);
        Write(world.Reason.Frame() is { } reason ? ReasonKeys[reason] : hint);
        FollowCursor(world.TextLook, armed: hint is not null);
    }

    /// <summary>Says a reason next to the cursor, until what it was said of changes.</summary>
    /// <param name="reason">One of <see cref="RoadEditReasons"/>.</param>
    public void Say(string reason) => _world!.Reason.Say(reason);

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

    private void OnKeyPressed(KeyPress press)
    {
        if (!_keys.TextFieldHasFocus
            && DialogGuard?.Delivers(down: true) != false
            && _world!.Resolver.TryResolve(
                _world.Selector.ActiveProfile, press, InputGesture.Press, Unconditioned.Instance, out var action)
            && action == DeleteAction)
        {
            _world.Input.Delete(Cursor);
        }
    }

    private void OnPointerLeft() => _pointer = null;

    private void OnPointerMoved(ScreenPoint point) => _pointer = new Vector2(point.X, point.Y);

    private void Write(TextKey? said)
    {
        if (said != _written)
        {
            _written = said;
            _reason.Text = said is { } key ? _catalogue.Text(key) : string.Empty;
        }
    }

    // The default shape, the one over the valley; a control keeps its own.
    private void ShowCross(bool armed)
    {
        if (armed != _crossShown)
        {
            _crossShown = armed;
            Godot.Input.SetDefaultCursorShape(armed ? Godot.Input.CursorShape.Cross : Godot.Input.CursorShape.Arrow);
        }
    }

    // Over the panel the reason would mix with the texts of the buttons. Its margin leaves room for the outline, which
    // the size of the label does not count.
    private static StyleBoxFlat BackingOf(int marginPx)
    {
        var backing = new StyleBoxFlat { BgColor = Colors.Black };
        backing.SetContentMarginAll(marginPx);
        return backing;
    }

    // Kept whole inside the window: the reasons are long. Hidden over the interface, where it would cover the very
    // buttons it asks to press.
    private void FollowCursor(TrenchViewParameters look, bool armed)
    {
        _reason.Visible = _written is not null && Cursor is not null;
        if (_reason.Visible)
        {
            _reason.Size = _reason.GetMinimumSize();
            var window = GetViewport().GetVisibleRect().Size;
            _reason.Position = armed
                ? ClearOfTheMagnet(_pointer!.Value, window, look.CursorOffsetPx)
                : (_pointer!.Value + (Vector2.One * look.CursorOffsetPx)).Min(window - _reason.Size).Max(Vector2.Zero);
        }
    }

    // With a gesture armed the text stays while the player looks for where to join, so it must not cover the magnet.
    private Vector2 ClearOfTheMagnet(Vector2 cursor, Vector2 window, float gapPx)
    {
        var placed = CursorTextPlacement.ClearOfTheMagnet(
            new ScreenPoint(cursor.X, cursor.Y),
            new ScreenPoint(_reason.Size.X, _reason.Size.Y),
            new ScreenPoint(window.X, window.Y),
            gapPx,
            _draw.AnnouncementOnScreen());
        return new Vector2(placed.X, placed.Y);
    }
}
