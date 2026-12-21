using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>A roads plan as the owner reads it, with where each of its sections begins on the map.</summary>
/// <param name="PlanModes">How each section was drawn, in the order of the sections (the command carries them).</param>
/// <param name="SectionStarts">The first point of each section: where the view goes to show a part.</param>
/// <param name="AdjustedParts">
/// For each section, whether each of its lines and arcs was opened to the minimum radius (ADR-0016 D3).
/// </param>
public sealed record AssembledRoadPlan(
    RoadPlan Plan,
    ImmutableArray<RoadPlanMode> PlanModes,
    ImmutableArray<Mm2> SectionStarts,
    ImmutableArray<ImmutableArray<bool>> AdjustedParts);

/// <summary>Turns the strokes of the plan of the tool into a roads plan of the simulation (ADR-0016 D2 and D3).</summary>
/// <param name="widthMm">The width of a dirt road, from the data of the roads.</param>
/// <param name="typeId">The id of the dirt road type, from the data of the roads.</param>
/// <param name="limits">The minimum radius of that type, the tolerance and the angles of a junction.</param>
public sealed class RoadPlanAssembler(int widthMm, int typeId, StraightStrokeLimits limits)
{
    // A stroke of a single point is a start that was never continued: it draws no road.
    private const int MinPointsOfASection = 2;

    // A stroke as it goes in the plan: where it begins, its canonical form, how it was drawn and what was opened.
    private sealed record AssembledStroke(Mm2 Start, Stroke Stroke, RoadPlanMode Mode, ImmutableArray<bool> Adjusted);

    /// <summary>
    /// One section per stroke with a road in it, following the terrain: a stroke with arcs as they were placed, in
    /// curve mode (CA-H050-5), and a straight one as a polyline with each kink rounded with the minimum radius
    /// (CA-H039-5). Each point keeps its anchor.
    /// </summary>
    public AssembledRoadPlan Assemble(IReadOnlyList<PlanStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var drawn = strokes.Where(stroke => stroke.Points.Count >= MinPointsOfASection)
            .Select(stroke => stroke.HasArcs ? AsPlaced(stroke) : Rounded(stroke))
            .OfType<AssembledStroke>()
            .ToList();

        return new(
            new RoadPlan([.. drawn.Select(stroke => SectionOf(stroke.Stroke))]),
            [.. drawn.Select(stroke => stroke.Mode)],
            [.. drawn.Select(stroke => stroke.Start)],
            [.. drawn.Select(stroke => stroke.Adjusted)]);
    }

    // [PREGUNTA: aplicada la recomendada] The lines between the arcs of a stroke are sent as they are, kinks and all:
    // the arcs were resolved by the tool (051), and rounding the kinks of that stroke would move them.
    private static AssembledStroke AsPlaced(PlanStroke stroke)
    {
        var points = stroke.Points.Select((point, i) => new StrokePoint(point, stroke.Anchors[i])).ToArray();
        var primitives = stroke.Spans.Select(span => span.Primitive).ToArray();

        return new(
            stroke.Points[0], new Stroke(points, primitives), RoadPlanMode.Curve,
            [.. stroke.Spans.Select(span => span.IsAdjusted)]);
    }

    // Rounding never moves a point it keeps, so each anchor goes back to the point at its position. A rounded kink is
    // no longer a point of the stroke and its anchor goes with it.
    private AssembledStroke? Rounded(PlanStroke stroke)
    {
        if (StraightStroke.Round([.. stroke.Points], widthMm, limits) is not { } fitted)
        {
            return null;
        }

        var anchors = new Dictionary<Mm2, Anchor>();
        for (var i = 0; i < stroke.Points.Count; i++)
        {
            anchors.TryAdd(stroke.Points[i], stroke.Anchors[i]);
        }

        var points = fitted.Stroke.Points.ToArray()
            .Select(point => point with { Anchor = anchors.GetValueOrDefault(point.Position) })
            .ToArray();
        var adjusted = Enumerable.Range(0, fitted.Stroke.Primitives.Length).Select(fitted.IsAdjusted);

        return new(
            stroke.Points[0], new Stroke(points, fitted.Stroke.Primitives), RoadPlanMode.Straight, [.. adjusted]);
    }

    private RoadPlanSection SectionOf(Stroke stroke) =>
        new(stroke, widthMm, typeId, RoadProfileMode.FollowTerrain);
}
