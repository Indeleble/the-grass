using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// Joins the roads tool of the valley frame by frame (story 018b-1b): the answer to the plan goes to the drawing and
/// the state of the plan to the panel, whose undo, redo, discard and confirm act on the plan (story 018b-2a) or on the
/// marks of Edit, with the dialogs of erasing them (story 142) and of demolishing marked walls (story 157-3). It also gives Edit its frame (story 141). No rules here:
/// they are those of <see cref="RoadToolFeed"/>.
/// </summary>
public sealed class RoadToolSession
{
    private readonly RoadToolFeed _feed;
    private readonly ToolSelector _selector;
    private readonly RoadToolNode _node;
    private readonly RoadEditNode _edit;
    private readonly ToolPanel _panel;
    private bool _ruledPanel;
    private long _drawnQueue;
    private DiscardableContent _discardable;

    public RoadToolSession(RoadToolFeed feed, ToolSelector selector, RoadToolNode node, RoadEditNode edit, ToolPanel panel)
    {
        (_feed, _selector, _node, _edit, _panel) = (feed, selector, node, edit, panel);
        panel.UndoPressed += feed.Undo;
        panel.RedoPressed += feed.Redo;
        panel.DiscardConfirmed += feed.Discard;
        panel.ConfirmPressed += feed.Confirm;

        // With marks, confirming only asks: what sends them is accepting the dialog.
        feed.EraseConfirmationRequested += panel.AskToErase;
        panel.EraseConfirmed += feed.AcceptErase;
        panel.EraseCancelled += feed.CancelErase;
        feed.DemolitionConfirmationRequested += panel.AskToDemolish;
        panel.DemolitionConfirmed += feed.AcceptDemolition;
        panel.DemolitionCancelled += feed.CancelDemolition;

        // Enter and the click on the last point confirm as the button does (story 081a), and so does Enter in Edit.
        node.ConfirmRequested += feed.Confirm;
        edit.ConfirmRequested += feed.Confirm;

        // There is one text next to the cursor for the whole tool, whichever the sub-tool that refuses.
        node.Refused += edit.Say;
    }

    /// <summary>Called every frame, after the valley took the publications; it builds nothing while nothing changes.</summary>
    public void Frame()
    {
        // Before the feed, which stops here while the plan is the same: the cursor moves all the same.
        _edit.Frame();
        if (!_feed.Frame(_selector.Active == ToolKind.Roads))
        {
            return;
        }

        _node.ShowResult(_feed.Result);
        ShowQueued();
        WritePanel();
        DropStaleDiscard();
    }

    private void ShowQueued()
    {
        if (_feed.QueuedVersion != _drawnQueue)
        {
            _drawnQueue = _feed.QueuedVersion;
            _node.ShowQueued(_feed.QueuedAxes());
        }
    }

    // What the player was asked about discarding is not what would be discarded now: a plan or some marks came back.
    private void DropStaleDiscard()
    {
        var discardable = _feed.Discardable;
        if (discardable == _discardable)
        {
            return;
        }

        _discardable = discardable;

        // The dialog is shared: while another tool rules, the question on it is that tool's.
        if (_selector.Active == ToolKind.Roads)
        {
            _panel.CloseDiscard();
        }
    }

    // The panel is shared: it is written only while roads rule it, and once more on losing it so that nothing of the
    // roads plan stays in sight (story 088b2). The mark of the queue in the world does not depend on this (2b-3).
    private void WritePanel()
    {
        var turn = ActivePanelSource.Of(_selector.Active, _feed.State, terrain: null);
        var rules = turn.Buttons == ToolKind.Roads;
        if (rules || _ruledPanel)
        {
            _panel.SetPlanState(Shown(turn.State, _feed.Discardable.Walls is not null));
        }

        _ruledPanel = rules;
    }

    private static ToolPanelState Shown(PanelPlanState state, bool marksAreWalls) =>
        new(state.Summary, state.IsCalculating, state.HasPlan, state.CanUndo, state.CanRedo)
        {
            Queued = state.Queued,
            Outcome = state.Outcome,
            Erase = state.Erase,
            LostMarks = state.LostMarks,
            MarksAreWalls = marksAreWalls,
        };
}
