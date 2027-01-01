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
    /// <summary>The plan as it would be built, with every width within the range of its type and its tight kinks marked, but
    /// for one that lays roads of the network again: moving a node of a tight curve is rejected as any other.</summary>
    public static RoadPlan Clamped(RoadPlan plan, IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(rules);

        var clamped = new RoadPlan([.. plan.Sections.Select(section => section with
        {
            Tight = default,
            WidthMm = Math.Clamp(
                section.WidthMm, rules.Types[section.TypeId].MinWidthMm, rules.Types[section.TypeId].MaxWidthMm),
        })]);

        return plan.Groups.IsEmpty ? TightKinks.Marked(clamped, rules) : clamped;
    }

    /// <summary>Adjustments never block; any part that is not buildable does (rule 5).</summary>
    public static bool IsConfirmable(PlanEvaluation evaluation)
    {
        ArgumentNullException.ThrowIfNull(evaluation);

        return evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable);
    }

    // The fitting of the geometry already opens a tight curve (rule 2): the evaluator checks its stroke. A kink
    // between two lines is a curve of radius 0, or a junction angle when its branches are too close (CU-05).
    internal static IEnumerable<ClassedReason> ReasonsOf(
        RoadPlan askedPlan, RoadPlan usedPlan, int section, IRoadRulesReader rules)
    {
        var (asked, used) = (askedPlan.Sections[section], usedPlan.Sections[section]);
        if (used.WidthMm != asked.WidthMm)
        {
            yield return ClassedReason.Adjusted(RoadPlanReasons.AdjustedWidth, asked.WidthMm, used.WidthMm);
        }

        var minRadiusMm = rules.Types[used.TypeId].MinCurveRadiusMm;
        var stroke = used.Stroke;
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
            if (!used.Tight.HasArc(i) && !ArcRadius.IsAtLeast(start, end, stroke.Primitives[i].SagittaMm, minRadiusMm))
            {
                yield return ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, minRadiusMm);
            }
        }

        foreach (var reason in KinkReasonsOf(used, rules.StrokeLimitsOf(used.TypeId)))
        {
            yield return reason;
        }

        // Roads of the network laid again: moving a node of a curve does not make the curve again, and only an arc under
        // the minimum radius rejects the move (herramientas-de-trazado, Edit; Clamped does not keep the groups).
        // [PREGUNTA: aplicada la recomendada]
        if (askedPlan.Groups.IsEmpty)
        {
            foreach (var reason in ArcJointReasonsOf(used, rules)
                .Concat(HiddenCornerReasonsOf(used, rules))
                .Concat(EndJointReasonsOf(usedPlan, section, rules)))
            {
                yield return reason;
            }
        }
    }

    // A line and an arc that are not tangent turn where they meet with no room for it: a curve under the minimum radius.
    private static IEnumerable<ClassedReason> ArcJointReasonsOf(RoadPlanSection section, IRoadRulesReader rules)
    {
        var curve = rules.StrokeLimitsOf(section.TypeId).Curve;
        for (var i = 0; i + 1 < section.Stroke.Primitives.Length; i++)
        {
            var (arriving, leaving) = (JointWay.Of(section.Stroke, i, toItsEnd: true), JointWay.Of(section.Stroke, i + 1, toItsEnd: false));
            if (IsLineAndArc(arriving, leaving) && !section.Tight.HasPoint(i + 1) && !StraightStroke.AreTangent(arriving, leaving, curve))
            {
                yield return ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, curve.MinRadiusMm);
            }
        }
    }

    // A corner with a line of a few millimetres in its middle turns half at each end of it, where the grid could turn the line
    // that much: it is a corner all the same.
    private static IEnumerable<ClassedReason> HiddenCornerReasonsOf(RoadPlanSection section, IRoadRulesReader rules)
    {
        var (stroke, curve) = (section.Stroke, rules.StrokeLimitsOf(section.TypeId).Curve);
        for (var i = 1; i + 1 < stroke.Primitives.Length; i++)
        {
            var (before, after) = (JointWay.Of(stroke, i - 1, toItsEnd: true), JointWay.Of(stroke, i + 1, toItsEnd: false));
            if (!section.Tight.HasPoint(i) && !section.Tight.HasPoint(i + 1)
                && (StraightStroke.HidesACorner(before, JointWay.Of(stroke, i, toItsEnd: true), after, curve)
                    || StraightStroke.HidesACorner(after, JointWay.Of(stroke, i, toItsEnd: false), before, curve)))
            {
                yield return ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, curve.MinRadiusMm);
            }
        }
    }

    // A line and an arc that are not tangent, of two sections, for a stroke comes split where its arcs start and end (story
    // 079): where exactly two sections of the plan end and the turn is gentle, a node of a curve. Any other turn is a corner
    // of the junctions.
    private static IEnumerable<ClassedReason> EndJointReasonsOf(RoadPlan plan, int section, IRoadRulesReader rules)
    {
        var stroke = plan.Sections[section].Stroke;
        foreach (var toItsEnd in new[] { false, true })
        {
            var primitive = toItsEnd ? stroke.Primitives.Length - 1 : 0;
            var way = JointWay.Of(stroke, primitive, toItsEnd);
            if (plan.Sections[section].Tight.HasPoint(toItsEnd ? primitive + 1 : 0)
                || OnlyOtherEndAt(plan, section, way.Joint) is not { } other || !IsLineAndArc(way, other.Way))
            {
                continue;
            }

            // Of two types, the strictest bound, as in a node of a curve (SmoothJoin).
            var curve = new[] { plan.Sections[section].TypeId, other.TypeId }
                .Select(type => rules.StrokeLimitsOf(type).Curve).MaxBy(limits => limits.MinRadiusMm);
            if (StraightStroke.IsGentleTurn(way, other.Way, curve) && !StraightStroke.AreTangent(way, other.Way, curve))
            {
                yield return ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, primitive, curve.MinRadiusMm);
            }
        }
    }

    // How the only end of another section at that point arrives there; null if there is none, or more than one.
    private static (JointWay Way, int TypeId)? OnlyOtherEndAt(RoadPlan plan, int section, Mm2 joint)
    {
        var ends = plan.Sections.SelectMany((other, i) => i == section
                ? []
                : new[]
                {
                    (Way: JointWay.Of(other.Stroke, 0, toItsEnd: false), other.TypeId),
                    (Way: JointWay.Of(other.Stroke, other.Stroke.Primitives.Length - 1, toItsEnd: true), other.TypeId),
                })
            .Where(end => end.Way.Joint == joint)
            .Take(2)
            .ToList();

        return ends.Count == 1 ? ends[0] : null;
    }

    private static bool IsLineAndArc(JointWay one, JointWay other) => (one.SagittaMm == 0) != (other.SagittaMm == 0);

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
                new(points[i].Position, points[i + 1].Position, points[i + 2].Position), section.WidthMm, limits);
            if (vertex == StraightVertex.TooSharp)
            {
                reasons.Add(ClassedReason.NotBuildable(JunctionLimits.AngleReason, i, i + 1));
            }
            else if (vertex == StraightVertex.Kink && !section.Tight.HasPoint(i + 1))
            {
                reasons.Add(ClassedReason.NotBuildable(RoadPlanReasons.MinRadius, i, limits.Curve.MinRadiusMm));
            }
        }

        return reasons;
    }
}
