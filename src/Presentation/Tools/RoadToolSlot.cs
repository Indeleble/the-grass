namespace TheGrass.Presentation.Tools;

/// <summary>
/// What the selector sees of the roads tool: the plan, what Edit has selected and what it has marked (rules 2b and 7).
/// Marks are a pending plan, but going back does not undo them.
/// </summary>
public sealed class RoadToolSlot(
    ToolPlan plan, RoadEditSight sight, RoadEditController edit, WallDemolitionController? walls = null) : IToolPlanSlot
{
    public bool HasContent => plan.HasContent || edit.Marked.Count > 0 || walls is { Marked.Count: > 0 };

    public bool TryStepBack() => sight.TryRelease() || plan.TryStepBack();

    public void ReleaseSelectionAndGesture()
    {
        sight.TryRelease();
        plan.ReleaseSelectionAndGesture();
    }

    public void FinishStroke() => plan.FinishStroke();
}
