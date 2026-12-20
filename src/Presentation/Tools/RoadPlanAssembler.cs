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

    /// <summary>
    /// One section per stroke with a road in it, a polyline that follows the terrain with each kink rounded with
    /// the minimum radius (CA-H039-5).
    /// </summary>
    public AssembledRoadPlan Assemble(IReadOnlyList<PlanStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var drawn = strokes.Where(stroke => stroke.Points.Count >= MinPointsOfASection)
            .Select(stroke => (Start: stroke.Points[0], Fitted: Rounded(stroke)))
            .Where(stroke => stroke.Fitted is not null)
            .ToList();
        var sections = drawn.Select(stroke => SectionOf(stroke.Fitted!.Stroke)).ToImmutableArray();
        var modes = drawn.Select(_ => RoadPlanMode.Straight).ToImmutableArray();

        return new(
            new RoadPlan(sections), modes, [.. drawn.Select(stroke => stroke.Start)], [.. drawn.Select(stroke => AdjustedOf(stroke.Fitted!))]);
    }

    private FittedStroke? Rounded(PlanStroke stroke) => StraightStroke.Round([.. stroke.Points], widthMm, limits);

    private static ImmutableArray<bool> AdjustedOf(FittedStroke fitted) =>
        [.. Enumerable.Range(0, fitted.Stroke.Primitives.Length).Select(fitted.IsAdjusted)];

    private RoadPlanSection SectionOf(Stroke stroke) =>
        new(stroke, widthMm, typeId, RoadProfileMode.FollowTerrain);
}
