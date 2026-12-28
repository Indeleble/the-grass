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
    ImmutableArray<ImmutableArray<bool>> AdjustedParts)
{
    /// <summary>
    /// For each section, the stroke it comes from, counted among those with a road in them: a stroke may give several
    /// sections, or none.
    /// </summary>
    public ImmutableArray<int> SectionStrokes { get; init; } = [];

    /// <summary>
    /// For each section, whether some part of it was opened and keeps the minimum radius. The arcs of two kinks with no
    /// room are adjusted too, but go under it (rule 11, "Dos quiebros muy juntos").
    /// </summary>
    public ImmutableArray<bool> SectionsAtMinRadius { get; init; } = [];
}

/// <summary>The road type the footbridge strokes are sent with.</summary>
public readonly record struct FootbridgeSections(int TypeId, int WidthMm);

/// <summary>Turns the strokes of the plan of the tool into a roads plan of the simulation (ADR-0016 D2 and D3).</summary>
/// <param name="widthMm">The width of a dirt road, from the data of the roads.</param>
/// <param name="typeId">The id of the dirt road type, from the data of the roads.</param>
/// <param name="limits">The minimum radius of that type, the tolerance and the angles of a junction.</param>
public sealed class RoadPlanAssembler(int widthMm, int typeId, StraightStrokeLimits limits)
{
    // A stroke of a single point is a start that was never continued: it draws no road.
    private const int MinPointsOfASection = 2;

    // A unit conversion.
    private const int TenthMmPerMm = 10;

    private readonly StrokeNodeLimits _nodeLimits = new(limits.Junctions.MinNodeSpacingMm, widthMm, limits);

    /// <summary>Null if the game has no footbridges, and then their strokes give no section.</summary>
    public FootbridgeSections? Footbridge { get; init; }

    /// <summary>Without them the ground is never asked, for who only needs the lines, off the thread of the view.
    /// </summary>
    public bool SetsHeights { get; init; } = true;

    // What the tool did to a line or arc: nothing, or adjusted it keeping the minimum radius, or going under it.
    private enum Opening
    {
        None,
        KeepingMinRadius,
        UnderMinRadius,
    }

    // A stroke or a part of it as it goes in the plan: its canonical form, how it was drawn and what was opened.
    private sealed record AssembledStroke(Stroke Stroke, RoadPlanMode Mode, ImmutableArray<Opening> Openings);

    // A line or arc of a side, from where the one before ends.
    private readonly record struct SidePart(StrokePoint End, Primitive Primitive, bool IsAdjusted);

    /// <summary>
    /// The sections of the strokes with a road in them, following the terrain. Each run of straight parts is a polyline
    /// with each kink rounded with the minimum radius (CA-H039-5), split at its points engaged to the network
    /// (CA-H043-5b); the arcs go as they were placed, and a stroke with any goes in curve mode (CA-H050-5, CA-H051-7).
    /// There is one section between each two nodes, those where a curve starts and ends included (rule 11, CA-H079-1).
    /// Each point keeps its anchor.
    /// </summary>
    public AssembledRoadPlan Assemble(IReadOnlyList<PlanStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var withRoad = strokes.Where(stroke => stroke.Points.Count >= MinPointsOfASection).ToList();
        var strokesThrough = StrokesThroughEachPoint(withRoad);
        var drawn = withRoad
            .SelectMany((stroke, index) => SidesOf(stroke, strokesThrough).Select(side => (Stroke: index, Side: side)))
            .ToList();

        return new(
            new RoadPlan([.. drawn.Select(section => SectionOf(withRoad[section.Stroke], section.Side.Stroke))]),
            [.. drawn.Select(section => section.Side.Mode)],
            [.. drawn.Select(section => section.Side.Stroke.Points[0].Position)],
            [.. drawn.Select(section => AdjustedOf(section.Side))])
        {
            SectionStrokes = [.. drawn.Select(section => section.Stroke)],
            SectionsAtMinRadius = [.. drawn.Select(section => section.Side.Openings.Contains(Opening.KeepingMinRadius))],
        };
    }

    // A footbridge of a game without them gives no section, but still counts as a stroke of the plan.
    private IEnumerable<AssembledStroke> SidesOf(PlanStroke stroke, Dictionary<Mm2, int> strokesThrough) =>
        stroke.Footbridge is not null && Footbridge is null
            ? []
            : RoundedSides(stroke, strokesThrough).SelectMany(BetweenNodes);

    private static ImmutableArray<bool> AdjustedOf(AssembledStroke side) =>
        [.. side.Openings.Select(opening => opening != Opening.None)];

    // Asked of the whole line or arc, before the nodes cut it: the rounding of its halves must not change the answer.
    private ImmutableArray<Opening> OpeningsOf(Stroke stroke, Func<int, bool> isAdjusted) =>
        [.. stroke.Primitives.ToArray().Select((primitive, i) => !isAdjusted(i)
            ? Opening.None
            : ArcRadius.IsAtLeast(
                stroke.Points[i].Position, stroke.Points[i + 1].Position, primitive.SagittaMm, limits.Curve.MinRadiusMm)
                ? Opening.KeepingMinRadius
                : Opening.UnderMinRadius)];

    // The nodes go in the plan as its own, so that the simulation deduces none and an order repeated does not depend on
    // how they are found (ADR-0016 D3). The two halves of an adjusted arc are both adjusted.
    private IEnumerable<AssembledStroke> BetweenNodes(AssembledStroke whole)
    {
        var primitive = 0;
        foreach (var part in StrokeNodes.Split(whole.Stroke, _nodeLimits))
        {
            var openings = ImmutableArray.CreateBuilder<Opening>(part.Primitives.Length);
            for (var i = 0; i < part.Primitives.Length; i++)
            {
                openings.Add(whole.Openings[primitive]);
                if (part.Points[i + 1].Position == whole.Stroke.Points[primitive + 1].Position)
                {
                    primitive++;
                }
            }

            yield return new(part, whole.Mode, openings.MoveToImmutable());
        }
    }

    // How many strokes of the plan have a point at each position: only looked up, never iterated.
    private static Dictionary<Mm2, int> StrokesThroughEachPoint(List<PlanStroke> strokes)
    {
        var through = new Dictionary<Mm2, int>();
        foreach (var point in strokes.SelectMany(stroke => stroke.Points.Distinct()))
        {
            through[point] = through.GetValueOrDefault(point) + 1;
        }

        return through;
    }

    // A middle point engaged to a node or a section, or on a point of another stroke of the plan (CA-H043-5c), is
    // where the road meets it: the rounding would take the road off it, so each side is rounded apart (rule 11,
    // "Quiebro enganchado"). Each side has sections of its own, because a corner inside one section is a kink the
    // evaluator rejects with the minimum radius, and because it resolves the anchors and joins the plan at the ends
    // of a section only. A click next to an arc splits too: as an end it is a click for the nodes, and the one the tool
    // put next to it gives way (rule 11, "mandan los clics").
    private IEnumerable<AssembledStroke> RoundedSides(PlanStroke stroke, Dictionary<Mm2, int> strokesThrough)
    {
        var from = 0;
        for (var i = 1; i < stroke.Points.Count; i++)
        {
            if (i == stroke.Points.Count - 1
                || stroke.Anchors[i].Kind != AnchorKind.None
                || strokesThrough[stroke.Points[i]] > 1
                || IsClickNextToAnArc(stroke, i))
            {
                if (Side(stroke, from, i) is { } side)
                {
                    yield return side;
                }

                from = i;
            }
        }
    }

    // The join of the two parts of a curve is a point of the tool, so it is no click although an arc touches it.
    private static bool IsClickNextToAnArc(PlanStroke stroke, int point) =>
        (stroke.Spans[point - 1].IsArc || stroke.Spans[point].IsArc) && stroke.Spans[point - 1].Join != CurveJoin.AtEnd;

    private AssembledStroke? Side(PlanStroke stroke, int first, int last)
    {
        var parts = PartsOf(stroke, first, last).ToArray();
        if (parts.Length == 0)
        {
            return null;
        }

        var start = new StrokePoint(stroke.Points[first], stroke.Anchors[first]);
        var side = new Stroke(
            [start, .. parts.Select(part => part.End)], [.. parts.Select(part => part.Primitive)]);
        var mode = stroke.HasArcs ? RoadPlanMode.Curve : RoadPlanMode.Straight;

        return new(side, mode, OpeningsOf(side, i => parts[i].IsAdjusted));
    }

    // Each run of lines is rounded as a straight stroke, whose ends never move, so the arcs stay as they were placed
    // (CA-H051-7). [PREGUNTA: aplicada la recomendada] The kink between a line and an arc not tangent to it is not
    // rounded: it asks for geometry that does not exist yet.
    private IEnumerable<SidePart> PartsOf(PlanStroke stroke, int first, int last)
    {
        var from = first;
        while (from < last)
        {
            var span = stroke.Spans[from];
            var to = from + 1;
            if (span.IsArc)
            {
                yield return new(new(stroke.Points[to], stroke.Anchors[to]), span.Primitive, span.IsAdjusted);
            }
            else
            {
                while (to < last && !stroke.Spans[to].IsArc)
                {
                    to++;
                }

                foreach (var part in RoundedRun(stroke, from, to))
                {
                    yield return part;
                }
            }

            from = to;
        }
    }

    // Rounding never moves a point it keeps, so each anchor goes back to the point at its position. A rounded kink is
    // no longer a point of the stroke and its anchor goes with it.
    private IEnumerable<SidePart> RoundedRun(PlanStroke stroke, int first, int last)
    {
        // Two straight halves of a curve leave their join inside the run, where it would pass for a click.
        var points = Enumerable.Range(first, last - first + 1)
            .Where(i => i == first || i == last || stroke.Spans[i - 1].Join != CurveJoin.AtEnd)
            .Select(i => stroke.Points[i]);
        if (StraightStroke.Round([.. points], widthMm, limits) is not { } fitted)
        {
            return [];
        }

        var anchors = new Dictionary<Mm2, Anchor>();
        for (var i = first; i <= last; i++)
        {
            anchors.TryAdd(stroke.Points[i], stroke.Anchors[i]);
        }

        var ends = fitted.Stroke.Points.ToArray()
            .Skip(1)
            .Select(point => point with { Anchor = anchors.GetValueOrDefault(point.Position) })
            .ToArray();

        return fitted.Stroke.Primitives.ToArray()
            .Select((primitive, i) => new SidePart(ends[i], primitive, fitted.IsAdjusted(i)));
    }

    private RoadPlanSection SectionOf(PlanStroke drawn, Stroke side) =>
        drawn.Footbridge is { } ends && Footbridge is { } type
            ? new(
                SetsHeights ? AtItsHeights(side, drawn, ends) : side,
                type.WidthMm,
                type.TypeId,
                RoadProfileMode.FollowTerrain)
            : new(side, widthMm, typeId, RoadProfileMode.FollowTerrain);

    // Only the ends of the stroke have a height of their own: the simulation ramps the deck between them.
    private static Stroke AtItsHeights(Stroke side, PlanStroke drawn, StrokeFootbridge ends)
    {
        int? HeightAt(Mm2 point) =>
            point == drawn.Points[0] ? ends.GroundTenthMm(point) + (ends.StartHeightMm * TenthMmPerMm)
            : point == drawn.Points[^1] ? ends.GroundTenthMm(point) + (ends.EndHeightMm * TenthMmPerMm)
            : null;

        return new(
            [.. side.Points.ToArray().Select(point => point with { HeightTenthMm = HeightAt(point.Position) })],
            [.. side.Primitives.ToArray()]);
    }
}
