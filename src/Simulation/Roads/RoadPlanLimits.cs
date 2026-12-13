using System;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary>The radius and width of a plan and what keeps it from being confirmed (roads rules 2, 5 and 13).
/// </summary>
public static class RoadPlanLimits
{
    public static RoadPlan Clamped(RoadPlan plan, IRoadRulesReader rules) =>
        throw new NotImplementedException($"{plan} {rules}");

    public static bool IsConfirmable(PlanEvaluation evaluation) =>
        throw new NotImplementedException($"{evaluation}");
}
