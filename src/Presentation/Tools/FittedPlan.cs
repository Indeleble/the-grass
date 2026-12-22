using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The plan as the click leaves it, fitted by the assembler of the tool (the plan of the ghost, story 046b): the
/// strokes of the plan with their bends rounded, as the evaluator reads them, and the section the click ends.
/// </summary>
/// <remarks>
/// The branches of a point of the plan and the new one are read off it with <see cref="AxisBranch"/> and the stops of
/// each stroke, as the evaluator reads a junction (P3 of the previa r570): the stroke as it was drawn has its corners
/// where the fitted one has arcs.
/// </remarks>
internal sealed class FittedPlan(ImmutableArray<RoadPlanSection> placed, RoadPlanSection click, Mm2 point)
{
    /// <summary>Null when the last section is not the one the click on the point ends.</summary>
    public static FittedPlan? Of(RoadPlan? withTheClick, ToolPlan plan, Mm2 point)
    {
        if (withTheClick is null || plan.CurrentPlanStroke is not { } current || withTheClick.Sections.IsEmpty)
        {
            return null;
        }

        // The assembler keeps the points it does not round, so the click ends a side from a point of the stroke.
        var click = withTheClick.Sections[^1];
        var points = click.Stroke.Points;
        return points[^1].Position == point && current.Points.Contains(points[0].Position)
            ? new FittedPlan(withTheClick.Sections[..^1], click, point)
            : null;
    }

    /// <summary>The new road, from the point back along the side the click ends.</summary>
    public JunctionBranch NewBranch(int id)
    {
        var axis = RoadPlanTopology.SampleAxis(click.Stroke);
        Array.Reverse(axis);
        return AxisBranch.Of(id, axis, click.WidthMm, AxisBranch.StopsOf(click.Stroke));
    }

    /// <summary>
    /// The site with its branches read off the fitted plan, for a point or a span of the plan; the site as drawn
    /// otherwise, or where the fitted plan does not have as many branches there (a ring the click closes is one
    /// section with the click).
    /// </summary>
    public JoinSite Site(JoinSite drawn, MagnetResult result)
    {
        var branches = result.Target switch
        {
            MagnetTarget.PlanSpan => AlongTheClosest(result.Stroke),
            MagnetTarget.PlanPoint => AtThePoint(),
            _ => null,
        };
        return branches is not null && branches.Length == drawn.Branches.Length ? drawn with { Branches = branches } : drawn;
    }

    // The two halves of the fitted section of the stroke the magnet stuck to that is nearest the foot, within half
    // its width: a foot further off its fitted axis is not on that road. The stroke in progress (no stroke) is one
    // section with the click when it has no anchors on its way, so it is read as drawn (previa r590 M1).
    private JunctionBranch[]? AlongTheClosest(PlanStroke? stroke)
    {
        var (closest, axis, bestSquared) = (-1, Array.Empty<Mm2>(), long.MaxValue);
        for (var i = 0; stroke is not null && i < placed.Length; i++)
        {
            if (!IsASideOf(placed[i].Stroke, stroke))
            {
                continue;
            }

            var candidate = RoadPlanTopology.SampleAxis(placed[i].Stroke);
            if (AxisQueries.ClosestPointOnAxis(point, [new AxisCandidate(i, candidate)], placed[i].WidthMm / 2) is { } near
                && near.SquaredDistanceMm2 < bestSquared)
            {
                (closest, axis, bestSquared) = (i, candidate, near.SquaredDistanceMm2);
            }
        }

        return closest < 0
            ? null
            : JoinSite.Along(axis, point, placed[closest].WidthMm, AxisBranch.StopsOf(placed[closest].Stroke));
    }

    // Each fitted section that ends at the point gives a branch, and one that passes through a point of its stroke
    // there gives its two halves.
    private JunctionBranch[] AtThePoint()
    {
        var branches = new List<JunctionBranch>();
        foreach (var section in placed)
        {
            var axis = RoadPlanTopology.SampleAxis(section.Stroke);
            var (stops, width) = (AxisBranch.StopsOf(section.Stroke), section.WidthMm);
            if (axis[0] == point)
            {
                branches.Add(AxisBranch.Of(branches.Count, axis, width, stops));
            }
            else if (axis[^1] == point)
            {
                branches.Add(AxisBranch.Of(branches.Count, [.. axis.Reverse()], width, stops));
            }
            else if (IsAPointOf(section.Stroke))
            {
                branches.AddRange(JoinSite.Along(axis, point, width, stops).Select(half => half with { SegmentId = branches.Count }));
            }
        }

        return [.. branches];
    }

    // The assembler keeps the points it does not round and ends each side at a point of the stroke.
    private static bool IsASideOf(Stroke section, PlanStroke stroke) =>
        stroke.Points.Contains(section.Points[0].Position) && stroke.Points.Contains(section.Points[^1].Position);

    private bool IsAPointOf(Stroke stroke)
    {
        foreach (var strokePoint in stroke.Points)
        {
            if (strokePoint.Position == point)
            {
                return true;
            }
        }

        return false;
    }
}
