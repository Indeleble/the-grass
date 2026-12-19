using System;
using System.Linq;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Fixed answers of the preview for the captures of story 018a-2, built over the plan that is drawn. Pure code, but
/// only the game's debug entry point uses it: the real answers come from the query (story 018b-1). They live here because the game names no type of the simulation.
/// </summary>
public static class PlanMarkSamples
{
    private const string SamplePlanId = "sample";
    private const long SampleCaptureStep = 0;

    /// <returns>The sample called 'mixed' (the parts take in turn each class), 'failed' or, for 'calculating', null.</returns>
    public static PreviewResult? Of(string name, ToolPlan plan) => name switch
    {
        "mixed" => PreviewResult.Success(SamplePlanId, plan.Version, SampleCaptureStep, Mixed(PartsOf(plan))),
        "calculating" => null,
        "failed" => PreviewResult.Failure(SamplePlanId, plan.Version, SampleCaptureStep, "sample: the query failed"),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Known samples: mixed, calculating, failed."),
    };

    // A stroke with fewer than two points is not a part of the plan.
    private static int PartsOf(ToolPlan plan) =>
        PlanConfirmation.StrokesSeen(plan).Count(stroke => stroke.Points.Count >= PlanMarkModel.MinPointsOfAPart);

    private static PlanEvaluation Mixed(int parts)
    {
        var evaluation = new PlanEvaluation();
        for (var part = 0; part < parts; part++)
        {
            switch (part % 3)
            {
                case 0:
                    evaluation.AddPart(PlanPartClass.Buildable);
                    break;
                case 1:
                    evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason(RoadPlanReasons.SlopeTooSteep, 0, 0));
                    break;
                default:
                    evaluation.AddPart(PlanPartClass.Adjusted, new PlanReason(RoadPlanReasons.JoinedNode, 0));
                    break;
            }
        }

        return evaluation;
    }
}
