using System;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The rules of a roads plan (roads rules 1 and 5), the same for the preview and for the command handler
/// (ADR-0016 D8). One part per section of the plan, in its order.
/// </summary>
public sealed class RoadPlanEvaluator : IPlanEvaluator<RoadPlan>
{
    private readonly IRoadRulesReader _rules;

    public RoadPlanEvaluator(IRoadRulesReader rules) => _rules = rules;

    public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result) =>
        throw new NotImplementedException(_rules.ToString());
}
