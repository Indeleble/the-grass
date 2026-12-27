using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// What the panel shows of the plan of the active tool. Whoever owns the plan builds a new one when something
/// changes (018b-1 gives the real answers); the panel redraws only when the instance changes.
/// </summary>
/// <param name="Summary">The last answer of the preview for the plan; null while there is none.</param>
/// <param name="IsCalculating">Whether a query is under way: the answer shown, if any, is the previous one.</param>
public sealed record ToolPanelState(
    PlanSummary? Summary, bool IsCalculating, bool HasPlan, bool CanUndo, bool CanRedo)
{
    /// <summary>How many orders of the tool wait in the queue; shown also with no plan (CA-H018b2b2-1).</summary>
    public int Queued { get; init; }

    /// <summary>What the last confirmation gave, such as why a plan came back; none if nothing to say.</summary>
    public TextKey? Outcome { get; init; }

    /// <summary>What is marked to be erased, shown instead of a plan; null with no marks.</summary>
    public EraseSummary? Erase { get; init; }

    /// <summary>How many marks were lost on their own, to be said.</summary>
    public int LostMarks { get; init; }

    /// <summary>Whether the last terrain order can still be cancelled; only the terrain tool shows it.</summary>
    public bool CanCancel { get; init; }

    /// <summary>No plan: the summary is empty and undo, redo and discard are off.</summary>
    public static ToolPanelState Empty { get; } = new(null, false, false, false, false);
}

/// <summary>
/// The panel of the active tool (story 017b, tools rules 2, 4 and 5): sub-tools, confirm with its counts, discard,
/// undo, redo, cancel of the last terrain order and the summary of the plan or of what is marked to be erased, with the
/// dialogs of discarding and of erasing. It runs no query and changes no plan:
/// it tells the selector the sub-tool and raises the actions for its owner. Only its own controls and the dialog take
/// the mouse.
/// </summary>
public partial class ToolPanel : Control, IModalDialog
{
    private static readonly TextKey ConfirmKey = new("tools.action.confirm");
    private static readonly TextKey DiscardKey = new("tools.action.discard");
    private static readonly TextKey UndoKey = new("tools.action.undo");
    private static readonly TextKey RedoKey = new("tools.action.redo");
    private static readonly TextKey CancelOrderKey = new("tools.action.cancel_order");
    private static readonly TextKey NoCancelOrderKey = new("tools.disabled.cancel_order");
    private static readonly TextKey ProblemsKey = new("tools.confirm.problems");
    private static readonly TextKey WarningsKey = new("tools.confirm.warnings");
    private static readonly TextKey NoUndoKey = new("tools.disabled.undo");
    private static readonly TextKey NoRedoKey = new("tools.disabled.redo");
    private static readonly TextKey NoDiscardKey = new("tools.disabled.discard");
    private static readonly TextKey CalculatingKey = new("tools.status.calculating");
    private static readonly TextKey QueryFailedKey = new("tools.status.query_failed");
    private static readonly TextKey QueuedKey = new("tools.status.queued");
    private static readonly TextKey LostMarksKey = new("tools.status.lost_marks");
    private static readonly TextKey EraseSectionsKey = new("tools.erase.sections");
    private static readonly TextKey EraseLengthKey = new("tools.erase.length");
    private static readonly TextKey EraseJunctionsKey = new("tools.erase.junctions");
    private static readonly TextKey DiscardQuestionKey = new("tools.discard.question");
    private static readonly TextKey DiscardMarksQuestionKey = new("tools.discard_marks.question");

    // Technical value: the decimals of a length shown, as those of the costs.
    private const int ShownDecimals = 1;

    private static readonly DialogTexts DiscardPlanTexts =
        new(new("tools.discard.title"), new("tools.discard.confirm"), new("tools.discard.keep"));

    private static readonly DialogTexts DiscardMarksTexts =
        new(new("tools.discard_marks.title"), new("tools.discard.confirm"), new("tools.discard_marks.keep"));

    private static readonly DialogTexts EraseTexts =
        new(new("tools.erase.title"), new("tools.erase.confirm"), new("tools.erase.cancel"));

    // Only the text of each sub-tool; which tool has it and in what order is the selector's.
    private static readonly Dictionary<SubTool, TextKey> SubToolNames = new()
    {
        [SubTool.Draw] = new("tools.sub.draw"),
        [SubTool.Edit] = new("tools.sub.edit"),
        [SubTool.Path] = new("tools.sub.path"),
        [SubTool.Footbridge] = new("tools.sub.footbridge"),
        [SubTool.Level] = new("tools.sub.level"),
        [SubTool.Excavate] = new("tools.sub.excavate"),
        [SubTool.Fill] = new("tools.sub.fill"),
        [SubTool.SlopedPlane] = new("tools.sub.sloped_plane"),
        [SubTool.Terrace] = new("tools.sub.terrace"),
        [SubTool.Wall] = new("tools.sub.wall"),
    };

    private readonly List<(Button Button, ToolKind Tool, SubTool Sub, TextKey Name)> _subTools = [];
    private readonly List<Label> _costLines = [];
    private Control _panel = null!;
    private Control _dialog = null!;
    private Button _confirm = null!;
    private Button _undo = null!;
    private Button _redo = null!;
    private Button _discard = null!;
    private Button _cancelOrder = null!;
    private Label _counts = null!;
    private Label _reasons = null!;
    private Label _status = null!;
    private Control _costs = null!;
    private ToolSelector? _selector;
    private CostTexts? _costTexts;
    private ITextCatalogue? _catalogue;
    private LanguageSubscription? _language;
    private ToolPanelState _state = ToolPanelState.Empty;
    private ToolPanelState? _drawnState;
    private ToolKind? _drawnTool;
    private bool _textsStale = true;

    // What the dialog of erasing breaks down; null while the dialog, if open, is that of discarding.
    private EraseSummary? _toErase;

    /// <summary>The player asked to confirm; the owner of the plan decides what that does (018b-2).</summary>
    public event Action? ConfirmPressed;

    public event Action? UndoPressed;

    public event Action? RedoPressed;

    /// <summary>The player accepted the dialog: the owner discards the plan.</summary>
    public event Action? DiscardConfirmed;

    /// <summary>The player accepted the dialog of <see cref="AskToErase"/>.</summary>
    public event Action? EraseConfirmed;

    /// <summary>The player closed it: nothing is erased.</summary>
    public event Action? EraseCancelled;

    /// <summary>The player asked to give up the last terrain order: at once, with no dialog.</summary>
    public event Action? CancelOrderPressed;

    /// <summary>While the dialog is open nothing below it acts (CA-H017b-4): the owners of the input read this.</summary>
    public bool IsDialogOpen => _dialog.Visible;

    bool IModalDialog.IsOpen => IsDialogOpen;

    /// <summary>As its first button (camera and controls, rule 15).</summary>
    public void Accept()
    {
        // Hidden first: accepting may ask again, if what was marked changed meanwhile.
        _dialog.Visible = false;
        if (_toErase is null)
        {
            DiscardConfirmed?.Invoke();
        }
        else
        {
            EraseConfirmed?.Invoke();
        }
    }

    /// <summary>As its second button: the plan or the marks stay (camera and controls, rule 15).</summary>
    public void Close()
    {
        _dialog.Visible = false;
        if (_toErase is not null)
        {
            EraseCancelled?.Invoke();
        }
    }

    /// <summary>Opens the dialog that breaks down what will be destroyed (tools rule 15).</summary>
    public void AskToErase(EraseSummary summary) => Open(summary);

    /// <summary>Closes the dialog of discarding, if it is open, with nothing discarded.</summary>
    public void CloseDiscard()
    {
        if (IsDialogOpen && _toErase is null)
        {
            Close();
        }
    }

    public override void _Ready()
    {
        _panel = GetNode<Control>("Panel");
        _dialog = GetNode<Control>("Dialog");
        _confirm = GetNode<Button>("Panel/Box/ConfirmRow/Confirm");
        _counts = GetNode<Label>("Panel/Box/ConfirmRow/Counts");
        _undo = GetNode<Button>("Panel/Box/EditRow/Undo");
        _redo = GetNode<Button>("Panel/Box/EditRow/Redo");
        _discard = GetNode<Button>("Panel/Box/EditRow/Discard");
        _reasons = GetNode<Label>("Panel/Box/Reasons");
        _status = GetNode<Label>("Panel/Box/Status");
        _costs = GetNode<Control>("Panel/Box/Costs");
        CreateSubToolButtons(GetNode<Control>("Panel/Box/SubTools"));
        // It takes no focus: a later Enter, meant to confirm a plan, must not cancel with no dialog.
        _cancelOrder = new Button { FocusMode = FocusModeEnum.None };
        GetNode<Control>("Panel/Box/EditRow").AddSibling(_cancelOrder);

        _confirm.Pressed += () => ConfirmPressed?.Invoke();
        _undo.Pressed += () => UndoPressed?.Invoke();
        _redo.Pressed += () => RedoPressed?.Invoke();
        _discard.Pressed += () => Open(toErase: null);
        _cancelOrder.Pressed += () => CancelOrderPressed?.Invoke();
        GetNode<Button>("Dialog/Center/Window/Box/Buttons/Discard").Pressed += Accept;
        GetNode<Button>("Dialog/Center/Window/Box/Buttons/Keep").Pressed += Close;
        Visible = false;
    }

    /// <summary>Starts showing the panel of a game; before this it is hidden. Once only.</summary>
    public void Attach(ToolSelector selector, ITextCatalogue catalogue)
    {
        if (_selector is not null)
        {
            throw new InvalidOperationException("The panel is already attached.");
        }

        _selector = selector;
        _catalogue = catalogue;
        _costTexts = new CostTexts(catalogue);
        _language = new LanguageSubscription(catalogue, () => _textsStale = true);
        Visible = true;
    }

    public override void _ExitTree() => _language?.Dispose();

    /// <summary>What the panel shows of the plan from now on.</summary>
    public void SetPlanState(ToolPanelState state) => _state = state;

    public override void _Process(double delta)
    {
        if (_selector is null || _catalogue is null)
        {
            return;
        }

        var active = _selector.Active;
        _panel.Visible = active is not null;
        if (active is null)
        {
            _dialog.Visible = false;
            return;
        }

        ShowSubTools(_selector, active.Value);
        if (_textsStale || !ReferenceEquals(_drawnState, _state) || _drawnTool != active)
        {
            Redraw(_catalogue);
            (_textsStale, _drawnState, _drawnTool) = (false, _state, active);
        }
    }

    // The focus is let go: a button below that keeps it would take the Enter that accepts the dialog.
    private void Open(EraseSummary? toErase)
    {
        _toErase = toErase;
        SetDialogTexts(_catalogue!);
        GetViewport().GuiReleaseFocus();
        _dialog.Visible = true;
    }

    private void CreateSubToolButtons(Control row)
    {
        foreach (var tool in Enum.GetValues<ToolKind>())
        {
            var number = 0;
            foreach (var sub in ToolSelector.SubToolsOf(tool))
            {
                if (!SubToolNames.TryGetValue(sub, out var name))
                {
                    throw new InvalidOperationException($"Sub-tool {sub} has no text key.");
                }

                var button = new Button { ToggleMode = true };
                var chosen = ++number;
                button.Pressed += () => _selector?.SelectSubTool(chosen);
                row.AddChild(button);
                _subTools.Add((button, tool, sub, name));
            }
        }
    }

    private void ShowSubTools(ToolSelector selector, ToolKind tool)
    {
        _cancelOrder.Visible = tool == ToolKind.Terrain;
        foreach (var (button, buttonTool, sub, _) in _subTools)
        {
            button.Visible = buttonTool == tool;
            button.SetPressedNoSignal(selector.ActiveSubTool == sub);
        }
    }

    private void Redraw(ITextCatalogue catalogue)
    {
        var state = _state;
        foreach (var (button, _, _, name) in _subTools)
        {
            button.Text = catalogue.Text(name);
        }

        _confirm.Text = catalogue.Text(ConfirmKey);
        _undo.Text = catalogue.Text(UndoKey);
        _redo.Text = catalogue.Text(RedoKey);
        _discard.Text = catalogue.Text(DiscardKey);
        _cancelOrder.Text = catalogue.Text(CancelOrderKey);
        _counts.Text = CountsText(catalogue, state.Summary);
        ShowDisabled(catalogue, _undo, state.CanUndo, NoUndoKey);
        ShowDisabled(catalogue, _redo, state.CanRedo, NoRedoKey);
        ShowDisabled(catalogue, _discard, state.HasPlan, NoDiscardKey);
        ShowDisabled(catalogue, _cancelOrder, state.CanCancel, NoCancelOrderKey);
        _reasons.Text = string.Join('\n', new[] { _undo, _redo, _discard, _cancelOrder }
            .Where(b => b.Visible && b.Disabled)
            .Select(b => b.TooltipText));
        _reasons.Visible = _reasons.Text.Length > 0;
        ShowSummary(catalogue, state);
        SetDialogTexts(catalogue);
    }

    // A control whose condition fails is disabled and says why, in its tooltip and in the line under the buttons.
    private static void ShowDisabled(ITextCatalogue catalogue, Button button, bool condition, TextKey reason)
    {
        button.Disabled = !condition;
        button.TooltipText = condition ? string.Empty : catalogue.Text(reason);
    }

    private void SetDialogTexts(ITextCatalogue catalogue)
    {
        var (texts, question) = _toErase is { } erase
            ? (EraseTexts, string.Join('\n', EraseLines(catalogue, erase)))
            : _state.Erase is not null
                ? (DiscardMarksTexts, catalogue.Text(DiscardMarksQuestionKey))
                : (DiscardPlanTexts, catalogue.Text(DiscardQuestionKey));
        GetNode<Label>("Dialog/Center/Window/Box/Title").Text = catalogue.Text(texts.Title);
        GetNode<Label>("Dialog/Center/Window/Box/Question").Text = question;
        GetNode<Button>("Dialog/Center/Window/Box/Buttons/Discard").Text = catalogue.Text(texts.Accept);
        GetNode<Button>("Dialog/Center/Window/Box/Buttons/Keep").Text = catalogue.Text(texts.Keep);
    }

    // What is destroyed, one thing per line; with no junction taken away, nothing is said of them.
    private static List<string> EraseLines(ITextCatalogue catalogue, EraseSummary erase)
    {
        var length = Math.Round((decimal)erase.LengthM, ShownDecimals);
        var lines = new List<string>(3)
        {
            catalogue.Format(EraseSectionsKey, TextArguments.Of(("count", erase.Sections))),
            catalogue.Format(EraseLengthKey, TextArguments.Of(("amount", length))),
        };
        if (erase.Junctions > 0)
        {
            lines.Add(catalogue.Format(EraseJunctionsKey, TextArguments.Of(("count", erase.Junctions))));
        }

        return lines;
    }

    private static string CountsText(ITextCatalogue catalogue, PlanSummary? summary)
    {
        if (summary is null)
        {
            return string.Empty;
        }

        var texts = new List<string>(2);
        if (summary.Problems > 0)
        {
            texts.Add(catalogue.Format(ProblemsKey, TextArguments.Of(("count", summary.Problems))));
        }

        if (summary.Warnings > 0)
        {
            texts.Add(catalogue.Format(WarningsKey, TextArguments.Of(("count", summary.Warnings))));
        }

        return string.Join(", ", texts);
    }

    private void ShowSummary(ITextCatalogue catalogue, ToolPanelState state)
    {
        // Without a plan the summary is empty; while calculating the previous answer stays, marked as such.
        var failed = !state.IsCalculating && state.Summary is { QueryFailed: true };
        var costs = state.HasPlan && state.Summary is { QueryFailed: false } summary
            ? summary.Costs
            : [];
        var plan = !state.HasPlan ? null
            : state.IsCalculating ? catalogue.Text(CalculatingKey)
            : failed ? catalogue.Text(QueryFailedKey)
            : null;
        _status.Text = StatusText(catalogue, state, plan);
        _status.Visible = _status.Text.Length > 0;
        ShowLines(state.Erase is { } erase ? EraseLines(catalogue, erase) : [.. costs.Select(_costTexts!.TextOf)]);
    }

    // The queue, then the state of the plan, the marks lost on their own and what the last confirmation gave (tools
    // rule 8).
    private static string StatusText(ITextCatalogue catalogue, ToolPanelState state, string? plan)
    {
        var lines = new List<string>(4);
        if (state.Queued > 0)
        {
            lines.Add(catalogue.Format(QueuedKey, TextArguments.Of(("count", state.Queued))));
        }

        if (plan is not null)
        {
            lines.Add(plan);
        }

        if (state.LostMarks > 0)
        {
            lines.Add(catalogue.Format(LostMarksKey, TextArguments.Of(("count", state.LostMarks))));
        }

        // A revalidation that failed over a preview that failed too says it once.
        if (state.Outcome is { } outcome && catalogue.Text(outcome) is var text && text != plan)
        {
            lines.Add(text);
        }

        return string.Join('\n', lines);
    }

    private void ShowLines(List<string> lines)
    {
        while (_costLines.Count < lines.Count)
        {
            var line = new Label();
            _costs.AddChild(line);
            _costLines.Add(line);
        }

        for (var i = 0; i < _costLines.Count; i++)
        {
            _costLines[i].Visible = i < lines.Count;
            if (i < lines.Count)
            {
                _costLines[i].Text = lines[i];
            }
        }
    }

    // What a dialog says besides its question.
    private sealed record DialogTexts(TextKey Title, TextKey Accept, TextKey Keep);
}
