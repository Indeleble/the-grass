using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// Joins the terrain tool of the valley frame by frame (story 088c): the answer to the plan goes to the drawing and,
/// while the terrain tool rules the panel, the state of the plan goes to it; its undo, redo, discard and confirm act
/// on the plan. No rules here: they are those of <see cref="TerrainToolFeed"/>. It runs after
/// <see cref="RoadToolSession"/> in each frame, so that it writes over the farewell of the roads.
/// </summary>
public sealed class TerrainToolSession
{
    private readonly TerrainToolFeed _feed;
    private readonly ToolSelector _selector;
    private readonly TerrainToolNode _node;
    private readonly ToolPanel _panel;
    private bool _ruledPanel;

    public TerrainToolSession(TerrainToolFeed feed, ToolSelector selector, TerrainToolNode node, ToolPanel panel)
    {
        (_feed, _selector, _node, _panel) = (feed, selector, node, panel);
        // The feed ignores them while its tool is closed, as that of the roads does.
        panel.UndoPressed += feed.Undo;
        panel.RedoPressed += feed.Redo;
        panel.DiscardConfirmed += feed.Discard;
        panel.ConfirmPressed += feed.Confirm;
        node.ConfirmRequested += feed.Confirm;
    }

    /// <summary>Called every frame, after that of the roads; it builds nothing while nothing changes.</summary>
    public void Frame()
    {
        var open = _selector.Active == ToolKind.Terrain;
        var changed = _feed.Frame(open);
        if (changed)
        {
            _node.ShowResult(_feed.Result);
        }

        // Written on getting the turn too, although nothing changed. On losing it the panel is emptied, unless the
        // roads have it: they have already written theirs in this frame.
        if ((open && (changed || !_ruledPanel)) || (!open && _ruledPanel && _selector.Active != ToolKind.Roads))
        {
            _panel.SetPlanState(Shown(ActivePanelSource.Of(_selector.Active, roads: null, TerrainState()).State));
        }

        _ruledPanel = open;
    }

    private PanelPlanState TerrainState() =>
        new(_feed.Summary, _feed.IsCalculating, _feed.HasPlan, _feed.CanUndo, _feed.CanRedo)
        {
            Queued = _feed.Queued.Count,
            Outcome = _feed.Status,
        };

    private static ToolPanelState Shown(PanelPlanState state) =>
        new(state.Summary, state.IsCalculating, state.HasPlan, state.CanUndo, state.CanRedo)
        {
            Queued = state.Queued,
            Outcome = state.Outcome,
        };
}
