using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Presentation.Tools;

/// <summary>The plan a tool asks about and the capture it is evaluated against.</summary>
internal sealed record PlanRequest<TPlan>(TPlan Plan, PreviewCapture Capture);

/// <summary>What is proper to each tool in asking about its plan.</summary>
/// <param name="Chunks">The chunks of the plan whose content, if it changes, makes the answer no longer hold.</param>
/// <param name="Request">What to ask over those chunks; null if the plan has nothing to ask about.</param>
internal sealed record PlanQuestion<TPlan>(
    string ToolId, Func<ImmutableArray<int>> Chunks, Func<ImmutableArray<int>, PlanRequest<TPlan>?> Request);

/// <summary>The strokes of a plan that enter a query, and the chunks of all it shows.</summary>
internal sealed class PlanStrokes(ToolPlan plan, Func<IReadOnlyList<PlanStroke>, ImmutableArray<int>> chunksOf)
{
    public ImmutableArray<PlanStroke> Kept => plan.Version < 0 ? default : [];

    public ImmutableArray<int> Chunks => plan.Version < 0 ? chunksOf([]) : [];
}

/// <summary>When a tool asks about its plan, and when the answer no longer holds.</summary>
internal sealed class PlanQuery<TPlan>(
    ToolPlan plan, CaptureBuilder capture, PreviewQuery<TPlan> seen, PlanQuestion<TPlan> question)
{
    public PreviewResult? Current => plan.Version < 0 ? seen.Current : null;

    public ImmutableArray<int> Declared(ImmutableArray<int> region) => plan.Version < 0 ? [] : region;

    public void PublicationApplied(ImmutableArray<int> builtFor) => _ = capture.Region;

    public bool Covers(ImmutableArray<int> region) => plan.Version < 0 && region.IsDefault;

    public void Frame() => _ = question.ToolId;

    public void FrameAwaiting(ImmutableArray<int> region) => _ = question.ToolId;

    public void Collect() => seen.Collect();
}
