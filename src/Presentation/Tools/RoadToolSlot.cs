using System;

namespace TheGrass.Presentation.Tools;

/// <summary>What the selector sees of the roads tool: the plan, what Edit has selected and what it has marked.</summary>
public sealed class RoadToolSlot(ToolPlan plan, RoadEditSight sight, RoadEditController edit) : IToolPlanSlot
{
    public bool HasContent => throw new NotImplementedException($"{plan}{sight}{edit}");

    public bool TryStepBack() => throw new NotImplementedException();

    public void ReleaseSelectionAndGesture() => throw new NotImplementedException();

    public void FinishStroke() => throw new NotImplementedException();
}
