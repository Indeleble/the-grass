using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>What the panel shows of the plan of one tool, or of its marks; the session turns it into the state of the
/// panel.</summary>
public sealed record PanelPlanState(
    PlanSummary? Summary, bool IsCalculating, bool HasPlan, bool CanUndo, bool CanRedo)
{
    public int Queued { get; init; }

    public TextKey? Outcome { get; init; }

    /// <summary>What is marked to be erased; null while the panel does not act on the marks or there are none.</summary>
    public EraseSummary? Erase { get; init; }

    /// <summary>How many marks were lost on their own since the player last acted on the marks.</summary>
    public int LostMarks { get; init; }

    public static PanelPlanState Empty { get; } = new(null, false, false, false, false);
}

/// <param name="Buttons">The tool the buttons of the panel act on; null if none.</param>
public sealed record PanelTurn(PanelPlanState State, ToolKind? Buttons);

/// <summary>Who rules the one panel the plan tools share (story 088b2).</summary>
public static class ActivePanelSource
{
    /// <param name="active">The open tool; null with none.</param>
    /// <param name="roads">The source of the roads tool; null while there is none.</param>
    /// <param name="terrain">The source of the terrain tool; null while there is none.</param>
    public static PanelTurn Of(ToolKind? active, PanelPlanState? roads, PanelPlanState? terrain)
    {
        var source = active switch
        {
            ToolKind.Roads => roads,
            ToolKind.Terrain => terrain,
            _ => null,
        };
        return new PanelTurn(source ?? PanelPlanState.Empty, active);
    }
}
