using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// Joins the roads tool of the valley frame by frame (story 018b-1b): the answer to the plan goes to the drawing and
/// the state of the plan to the panel, whose undo, redo, discard and confirm act on the plan (story 018b-2a). No rules
/// here: they are those of <see cref="RoadToolFeed"/>.
/// </summary>
public sealed class RoadToolSession
{
    private readonly RoadToolFeed _feed;
    private readonly ToolSelector _selector;
    private readonly RoadToolNode _node;
    private readonly ToolPanel _panel;

    public RoadToolSession(RoadToolFeed feed, ToolSelector selector, RoadToolNode node, ToolPanel panel)
    {
        (_feed, _selector, _node, _panel) = (feed, selector, node, panel);
        panel.UndoPressed += feed.Undo;
        panel.RedoPressed += feed.Redo;
        panel.DiscardConfirmed += feed.Discard;
        panel.ConfirmPressed += feed.Confirm;

        // Enter and the click on the last point confirm as the button does (story 081a).
        node.ConfirmRequested += feed.Confirm;
    }

    /// <summary>Called every frame, after the valley took the publications; it builds nothing while nothing changes.</summary>
    public void Frame()
    {
        var open = _selector.Active == ToolKind.Roads;
        if (!_feed.Frame(open))
        {
            return;
        }

        _node.ShowResult(_feed.Result);
        _panel.SetPlanState(new ToolPanelState(
            _feed.Summary, _feed.IsCalculating, _feed.HasPlan, _feed.CanUndo, _feed.CanRedo)
        {
            // The panel of another tool does not count the roads orders; the mark in the world does (2b-3).
            Queued = open ? _feed.Queued.Count : 0,
            Outcome = RoadRejectionTexts.StatusOf(_feed.Outcome),
        });
    }
}
