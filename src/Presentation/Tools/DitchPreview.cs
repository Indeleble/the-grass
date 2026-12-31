using TheGrass.Simulation.Preview;

#pragma warning disable CA1822 // Signatures only.
namespace TheGrass.Presentation.Tools;

/// <summary>The evaluator of the ditches behind the query of the previews (ADR-0016 D7).</summary>
public sealed class DitchPreview(DitchPlanEvaluator evaluator) : IPlanEvaluator<DitchPlan>
{
    private readonly DitchPlanEvaluator _evaluator = evaluator;

    public DitchPlanPreview? DetailOf(PreviewResult result) => null;

    public void Evaluate(in DitchPlan plan, IWorldReaders world, PlanEvaluation result)
    {
    }
}
