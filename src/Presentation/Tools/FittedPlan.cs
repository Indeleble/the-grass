using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The plan as the click leaves it, fitted by the assembler of the tool (the plan of the ghost, story 046b): the
/// strokes of the plan with their bends rounded and split at their nodes, as the evaluator reads them, and the section
/// the click ends.
/// </summary>
/// <remarks>
/// The branches of a point of the plan and the new one are read off it with <see cref="AxisBranch"/> and the stops of
/// each stroke, as the evaluator reads a junction (P3 of the previa r570): the stroke as it was drawn has its corners
/// where the fitted one has arcs.
/// </remarks>
internal sealed class FittedPlan
{
    private readonly ImmutableArray<RoadPlanSection> _placed;
    private readonly RoadPlanSection _click;
    private readonly Mm2 _point;

    // The stroke of each section: null for the one in progress.
    private readonly PlanStroke?[] _strokes;

    private FittedPlan(ImmutableArray<RoadPlanSection> sections, PlanStroke?[] strokes, Mm2 point)
    {
        (_placed, _click, _point) = (sections[..^1], sections[^1], point);
        _strokes = strokes;
    }

    /// <summary>Null when the sections are not those of the strokes of the plan and of the click on the point.</summary>
    public static FittedPlan? Of(RoadPlan? withTheClick, ToolPlan plan, Mm2 point)
    {
        if (withTheClick is null || plan.CurrentPlanStroke is not { } current || withTheClick.Sections.IsEmpty)
        {
            return null;
        }

        var drawn = plan.Strokes.Where(stroke => stroke.Points.Count >= PlanMarkModel.MinPointsOfAPart)
            .Select(stroke => ((PlanStroke?)stroke, stroke.Points[0], stroke.Points[^1]))
            .Append((null, current.Points[0], point))
            .ToList();
        return StrokesOf(withTheClick.Sections, drawn) is { } strokes
            ? new FittedPlan(withTheClick.Sections, strokes, point)
            : null;
    }

    // The assembler sends the sections of each stroke in a row, in the order of the strokes, from its first point to its
    // last one. A stroke that passes by its last point before it ends goes on, as what follows does not start the next.
    private static PlanStroke?[]? StrokesOf(
        ImmutableArray<RoadPlanSection> sections, List<(PlanStroke? Stroke, Mm2 First, Mm2 Last)> drawn)
    {
        var strokes = new PlanStroke?[sections.Length];
        var at = 0;
        for (var i = 0; i < sections.Length; i++)
        {
            strokes[i] = drawn[at].Stroke;
            var isTheLast = i == sections.Length - 1;
            if (sections[i].Stroke.Points[^1].Position == drawn[at].Last
                && (isTheLast || (at + 1 < drawn.Count && sections[i + 1].Stroke.Points[0].Position == drawn[at + 1].First)))
            {
                at++;
            }
        }

        return at == drawn.Count && sections[0].Stroke.Points[0].Position == drawn[0].First ? strokes : null;
    }

    /// <summary>The new road, from the point back along the side the click ends.</summary>
    public JunctionBranch NewBranch(int id)
    {
        var axis = RoadPlanTopology.SampleAxis(_click.Stroke);
        Array.Reverse(axis);
        return AxisBranch.Of(id, axis, _click.WidthMm, AxisBranch.StopsOf(_click.Stroke));
    }

    /// <summary>
    /// The site with its branches read off the fitted plan, for a point or a span of the plan; the site as drawn
    /// otherwise, or where the fitted plan does not have as many branches there (a ring the click closes before any
    /// curve is one section with the click, and a bend that was rounded is no point of the plan).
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

    // The two halves of the fitted section of the stroke the magnet stuck to (none: the one in progress) that is nearest
    // the foot, within half its width: a foot further off its fitted axis is not on that road. On the section the click
    // itself ends, it is read as drawn (previa r590 M1).
    private JunctionBranch[]? AlongTheClosest(PlanStroke? stroke)
    {
        var (closest, axis, bestSquared) = (-1, Array.Empty<Mm2>(), long.MaxValue);
        for (var i = 0; i < _placed.Length; i++)
        {
            if (_strokes[i] != stroke)
            {
                continue;
            }

            var candidate = RoadPlanTopology.SampleAxis(_placed[i].Stroke);
            if (AxisQueries.ClosestPointOnAxis(_point, [new AxisCandidate(i, candidate)], _placed[i].WidthMm / 2) is { } near
                && near.SquaredDistanceMm2 < bestSquared)
            {
                (closest, axis, bestSquared) = (i, candidate, near.SquaredDistanceMm2);
            }
        }

        return closest < 0
            ? null
            : JoinSite.Along(axis, _point, _placed[closest].WidthMm, AxisBranch.StopsOf(_placed[closest].Stroke));
    }

    // Each fitted section that ends at the point gives a branch, and one that passes through a point of its stroke
    // there gives its two halves.
    private JunctionBranch[] AtThePoint()
    {
        var branches = new List<JunctionBranch>();
        foreach (var section in _placed)
        {
            var axis = RoadPlanTopology.SampleAxis(section.Stroke);
            var (stops, width) = (AxisBranch.StopsOf(section.Stroke), section.WidthMm);
            if (axis[0] == _point)
            {
                branches.Add(AxisBranch.Of(branches.Count, axis, width, stops));
            }
            else if (axis[^1] == _point)
            {
                branches.Add(AxisBranch.Of(branches.Count, [.. axis.Reverse()], width, stops));
            }
            else if (IsAPointOf(section.Stroke))
            {
                branches.AddRange(JoinSite.Along(axis, _point, width, stops).Select(half => half with { SegmentId = branches.Count }));
            }
        }

        return [.. branches];
    }

    private bool IsAPointOf(Stroke stroke)
    {
        foreach (var strokePoint in stroke.Points)
        {
            if (strokePoint.Position == _point)
            {
                return true;
            }
        }

        return false;
    }
}
