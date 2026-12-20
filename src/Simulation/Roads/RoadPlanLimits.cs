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

    /// <summary>
    /// The limits a straight stroke of that type is rounded with: its minimum radius, the geometric tolerance
    /// and the angles of a junction (ADR-0016 D3).
    /// </summary>
    public static StraightStrokeLimits StrokeLimitsOf(IRoadRulesReader rules, int typeId)
    {
        ArgumentNullException.ThrowIfNull(rules);

        return new(
            new CurveLimits(rules.Types[typeId].MinCurveRadiusMm, rules.JunctionShape.ToleranceMm), rules.JunctionLimits);
    }

    // The fitting of the geometry already opens a tight curve (rule 2): the evaluator checks its stroke. A kink
    // between two lines is a curve of radius 0, or a junction angle when its branches are too close (CU-05).
    internal static IEnumerable<ClassedReason> ReasonsOf(
        RoadPlanSection asked, RoadPlanSection used, IRoadRulesReader rules)
    {
        if (used.WidthMm != asked.WidthMm)
        {
            yield return ClassedReason.Adjusted(RoadPlanReasons.AdjustedWidth, asked.WidthMm, used.WidthMm);
        }

        var minRadiusMm = rules.Types[used.TypeId].MinCurveRadiusMm;
        var stroke = used.Stroke;
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
            if (!ArcRadius.IsAtLeast(start, end, stroke.Primitives[i].SagittaMm, minRadiusMm))
            {
                yield return ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, minRadiusMm);
            }
        }

        foreach (var reason in KinkReasonsOf(used, StrokeLimitsOf(rules, used.TypeId)))
        {
            yield return reason;
        }
    }

    private static List<ClassedReason> KinkReasonsOf(RoadPlanSection section, StraightStrokeLimits limits)
    {
        var points = section.Stroke.Points;
        var primitives = section.Stroke.Primitives;
        var reasons = new List<ClassedReason>();
        for (var i = 0; i + 1 < primitives.Length; i++)
        {
            if (primitives[i].SagittaMm != 0 || primitives[i + 1].SagittaMm != 0)
            {
                continue;
            }

            var vertex = StraightStroke.Classify(
                points[i].Position, points[i + 1].Position, points[i + 2].Position, section.WidthMm, limits);
            if (vertex == StraightVertex.TooSharp)
            {
                reasons.Add(ClassedReason.NotBuildable(JunctionLimits.AngleReason, i, i + 1));
            }
            else if (vertex == StraightVertex.Kink)
            {
                reasons.Add(ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, limits.Curve.MinRadiusMm));
            }
        }

        return reasons;
    }

}
