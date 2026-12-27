using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// Joins the roads tool of the valley frame by frame (story 018b-1b): the answer to the plan goes to the drawing and
/// the state of the plan to the panel, whose undo, redo, discard and confirm act on the plan (story 018b-2a). It also
/// gives Edit its frame (story 141). No rules here: they are those of <see cref="RoadToolFeed"/>.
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

    public RoadToolSession(RoadToolFeed feed, ToolSelector selector, RoadToolNode node, RoadEditNode edit, ToolPanel panel)
    {
        (_feed, _selector, _node, _edit, _panel) = (feed, selector, node, edit, panel);
        panel.UndoPressed += feed.Undo;
        panel.RedoPressed += feed.Redo;
        panel.DiscardConfirmed += feed.Discard;
        panel.ConfirmPressed += feed.Confirm;

        // Enter and the click on the last point confirm as the button does (story 081a).
        node.ConfirmRequested += feed.Confirm;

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
    }

    private void ShowQueued()
    {
        if (_feed.QueuedVersion != _drawnQueue)
        {
            _drawnQueue = _feed.QueuedVersion;
            _node.ShowQueued(_feed.QueuedAxes());
        }
    }

    // The panel is shared: it is written only while roads rule it, and once more on losing it so that nothing of the
    // roads plan stays in sight (story 088b2). The mark of the queue in the world does not depend on this (2b-3).
    private void WritePanel()
    {
        var turn = ActivePanelSource.Of(_selector.Active, RoadsState(), terrain: null);
        var rules = turn.Buttons == ToolKind.Roads;
        if (rules || _ruledPanel)
        {
            _panel.SetPlanState(Shown(turn.State));
        }

        _ruledPanel = rules;
    }

    private PanelPlanState RoadsState() =>
        new(_feed.Summary, _feed.IsCalculating, _feed.HasPlan, _feed.CanUndo, _feed.CanRedo)
        {
            Queued = _feed.Queued.Count,
            Outcome = RoadRejectionTexts.StatusOf(_feed.Outcome),
        };

    private static ToolPanelState Shown(PanelPlanState state) =>
        new(state.Summary, state.IsCalculating, state.HasPlan, state.CanUndo, state.CanRedo)
        {
            Queued = state.Queued,
            Outcome = state.Outcome,
        };
}
