using System;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The readers of a query of the ditches, whose evaluator reads the capture itself; with no capture, every
/// reading fails with the reason.</summary>
internal sealed class DitchReaders(WorldCapture? capture, string? error) : IWorldReaders
{
    public WorldCapture Capture => capture ?? throw new InvalidOperationException(error ?? "No capture.");

    public IRoadNetworkReader Roads => new CaptureRoadReader(Capture);

    public ITerrainReader Terrain => new CaptureTerrainReader(Capture);
}

/// <summary>
/// The evaluator of the ditches behind the query of the previews (ADR-0016 D7): one part per ditch, with its reasons
/// as codes, or one for the whole plan if it gives no ditch. What else the evaluator says of each one, the view draws
/// and the command comes from, so it is kept beside the evaluation.
/// </summary>
public sealed class DitchPreview(DitchPlanEvaluator evaluator) : IPlanEvaluator<DitchPlan>
{
    /// <summary>The id of the reason of a plan whose strokes are all inside holes (tools rule 5).</summary>
    public const string PlanChangesNothing = "plan_changes_nothing";

    // Written by the thread of the query and read by that of the view; it goes when its evaluation does.
    private readonly ConditionalWeakTable<PlanEvaluation, DitchPlanPreview> _details = new();

    /// <returns>What the evaluator said of the plan of that answer; null for a failed query.</returns>
    public DitchPlanPreview? DetailOf(PreviewResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.Evaluation is { } evaluation && _details.TryGetValue(evaluation, out var detail) ? detail : null;
    }

    public void Evaluate(in DitchPlan plan, IWorldReaders world, PlanEvaluation result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var detail = evaluator.Evaluate(plan, ((DitchReaders)world).Capture);
        foreach (var trace in detail.Traces)
        {
            result.AddPart(trace.Class, [.. trace.Findings.Select(finding => new PlanReason(finding.Reason))]);
        }

        if (detail.Traces.IsEmpty)
        {
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason(PlanChangesNothing));
        }

        _details.Add(result, detail);
    }
}
