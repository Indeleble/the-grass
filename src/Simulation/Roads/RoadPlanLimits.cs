using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary>The radius and width of a plan and what keeps it from being confirmed (roads rules 2, 5 and 13).
/// </summary>
public static class RoadPlanLimits
{
    /// <summary>The plan as it would be built, with every width within the range of its type.</summary>
    public static RoadPlan Clamped(RoadPlan plan, IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(rules);

        return new([.. plan.Sections.Select(section => section with
        {
            WidthMm = Math.Clamp(
                section.WidthMm, rules.Types[section.TypeId].MinWidthMm, rules.Types[section.TypeId].MaxWidthMm),
        })]);
    }

    /// <summary>Adjustments never block; any part that is not buildable does (rule 5).</summary>
    public static bool IsConfirmable(PlanEvaluation evaluation)
    {
        ArgumentNullException.ThrowIfNull(evaluation);

        return evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable);
    }

    // The fitting of the geometry already opens a tight curve (rule 2): the evaluator only checks its stroke.
    internal static IEnumerable<ClassedReason> ReasonsOf(
        RoadPlanSection asked, RoadPlanSection used, RoadTypeLimits limits)
    {
        if (used.WidthMm != asked.WidthMm)
        {
            yield return ClassedReason.Adjusted(RoadPlanReasons.AdjustedWidth, asked.WidthMm, used.WidthMm);
        }

        var stroke = used.Stroke;
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
            if (!ArcRadius.IsAtLeast(start, end, stroke.Primitives[i].SagittaMm, limits.MinCurveRadiusMm))
            {
                yield return ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, limits.MinCurveRadiusMm);
            }
        }
    }
}
