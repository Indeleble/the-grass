using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The parameters of the magnet: the values of the drawing tools data (story 042) and the node spacing of the roads
/// data. Presentation does not reference the content, so whoever builds the tool copies them here (story 045).
/// </summary>
/// <param name="SnapDistancePx">`snap_distance_px`.</param>
/// <param name="MaxSnapDistanceM">`max_snap_distance_m`.</param>
/// <param name="MaxLayoutMPerPx">`max_layout_m_per_px`.</param>
/// <param name="MinNodeSpacingMm">`min_node_spacing_m`, in millimetres as the plan takes it.</param>
public sealed record RoadMagnetParameters(
    double SnapDistancePx, double MaxSnapDistanceM, double MaxLayoutMPerPx, int MinNodeSpacingMm);

/// <summary>How the frame sees the ground, through the projection of the camera (camera and controls, rule 10).</summary>
public interface IMagnetScreen
{
    /// <summary>How many metres a pixel covers at the point under the cursor (F3).</summary>
    double MetresPerPixelAtCursor { get; }

    /// <summary>The distance on screen from the cursor to a point of the ground at its height.</summary>
    /// <param name="heightTenthMm">The height of the point, or null for the terrain under it.</param>
    /// <returns>Null when the point is not in front of the camera.</returns>
    double? PixelsFromCursor(Mm2 point, int? heightTenthMm);
}

/// <summary>What the magnet stuck the cursor to.</summary>
public enum MagnetTarget
{
    None,
    Node,
    Section,
    PlanPoint,
    PlanSpan,
}

/// <summary>The resolved point of the cursor and what it is attached to (ADR-0016 D10).</summary>
/// <param name="Point">The resolved point, rounded to the millimetre once.</param>
/// <param name="Anchor">The existing node or section the point joins; none for the ground and for the plan.</param>
public readonly record struct MagnetResult(Mm2 Point, Anchor Anchor, MagnetTarget Target)
{
    /// <summary>The finished stroke of the plan the point is on; null for the network and the stroke in progress.</summary>
    public PlanStroke? Stroke { get; init; }

    /// <summary>The point of <see cref="Stroke"/> the result is, or -1 when it is on one of its spans.</summary>
    public int PointIndex { get; init; }

    /// <summary>A candidate was within reach but a pixel covers too much ground to join: "come closer to join".</summary>
    public bool MustComeCloser { get; init; }

    /// <summary>
    /// The cursor would engage the last point of the stroke in progress if it were a candidate, with the magnet on or
    /// off: the click confirms instead of placing a point (rule 11, story 081a).
    /// </summary>
    public bool OnLastPoint { get; init; }
}

/// <summary>
/// The magnet to nodes and sections of the roads tool (rule 11): sticks the point of the ground to the node or the
/// section near it, of the network or of the plan itself.
/// </summary>
/// <remarks>
/// Every distance on the ground is decided in whole millimetres; only the distance on screen, which ADR-0016 D10 asks
/// for in pixels, is a double from the projection, and it never reaches the command.
/// </remarks>
public sealed class RoadMagnet
{
    // Universal: the grid of ADR-0016 D2 is in millimetres. The same rounding as the plan, so the point is the same.
    private const int MillimetresPerMetre = 1000;
    private const int NoPoint = -1;

    private readonly RoadMagnetParameters _parameters;
    private readonly ToolPlan _plan;
    private readonly Func<PublishedRoadNetwork?> _network;
    private readonly long _spacingSquared;
    private readonly long _maxSnapSquared;
    private readonly int _reachMm;

    /// <param name="network">The network of the last publication the view took; null before the first.</param>
    public RoadMagnet(RoadMagnetParameters parameters, ToolPlan plan, Func<PublishedRoadNetwork?> network)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(network);
        (_parameters, _plan, _network) = (parameters, plan, network);
        var maxSnapMm = ToMillimetres(parameters.MaxSnapDistanceM);
        _spacingSquared = (long)parameters.MinNodeSpacingMm * parameters.MinNodeSpacingMm;
        _maxSnapSquared = (long)maxSnapMm * maxSnapMm;
        _reachMm = Math.Max(maxSnapMm, parameters.MinNodeSpacingMm);
    }

    /// <summary>The point of the ground under the cursor, stuck to the best candidate in reach, if any (rule 11).</summary>
    /// <param name="isOn">The option is on and "suspend magnet" is not held.</param>
    public MagnetResult Resolve(double xMetres, double zMetres, IMagnetScreen screen, bool isOn)
    {
        ArgumentNullException.ThrowIfNull(screen);
        var ground = new Mm2(ToMillimetres(xMetres), ToMillimetres(zMetres));
        var free = new MagnetResult(ground, default, MagnetTarget.None)
        {
            PointIndex = NoPoint,
            OnLastPoint = IsOnTheLastPoint(ground, screen),
        };
        if (!isOn)
        {
            return free;
        }

        var engaged = Reached(ground).Where(reach => Engages(ground, reach.Measured, reach.MeasuredHeight, screen))
            .Select(reach => reach.Sticks)
            .ToList();
        if (engaged.Count == 0)
        {
            return free;
        }

        // The last point is under the cursor only if the magnet would choose it were it a candidate (rule 4); what
        // the magnet shows is still the best real candidate.
        var onLastPoint = free.OnLastPoint && WouldChooseTheLastPoint(engaged, screen);
        if (screen.MetresPerPixelAtCursor > _parameters.MaxLayoutMPerPx)
        {
            return free with { MustComeCloser = true, OnLastPoint = onLastPoint };
        }

        return Best(engaged, screen).Result with { OnLastPoint = onLastPoint };
    }

    private bool WouldChooseTheLastPoint(List<Candidate> engaged, IMagnetScreen screen)
    {
        var lastPoint = LastPointCandidate();
        return ReferenceEquals(Best([.. engaged, lastPoint], screen), lastPoint);
    }

    // The last point of the stroke in progress is no candidate, but the cursor that would engage it is over it: the
    // same distances, so that a click there never places another point closer than the spacing (rule 11, story 081a).
    // Read from the live points, not CurrentPlanStroke: that copies the stroke, and this runs every frame (r646 m-2).
    private bool IsOnTheLastPoint(Mm2 ground, IMagnetScreen screen) =>
        _plan.CurrentStroke is { Count: > 0 } current && Engages(ground, current[^1], null, screen);

    // The last point as the candidate it would be, measured as IsOnTheLastPoint measures it: on the terrain.
    private Candidate LastPointCandidate()
    {
        var last = _plan.CurrentStroke.Count - 1;
        var result = new MagnetResult(_plan.CurrentStroke[last], default, MagnetTarget.PlanPoint) { PointIndex = last };
        return new(result, null, ((long)_plan.Strokes.Count << 32) + last);
    }

    // A node of the network or of the plan wins over a section; then the closer on screen; then the network; then
    // the lower id (for the plan, its order in the plan).
    private static Candidate Best(List<Candidate> engaged, IMagnetScreen screen) => engaged.MinBy(candidate => (
        candidate.IsNode ? 0 : 1,
        screen.PixelsFromCursor(candidate.Result.Point, candidate.HeightTenthMm) ?? double.PositiveInfinity,
        candidate.Result.Target is MagnetTarget.Node or MagnetTarget.Section ? 0 : 1,
        candidate.Order))!;

    // Within the pixels and the metres, or closer than the node spacing whatever the screen says (rule 11).
    private bool Engages(Mm2 ground, Mm2 point, int? heightTenthMm, IMagnetScreen screen)
    {
        var squared = SquaredDistance(ground, point);
        if (squared < _spacingSquared)
        {
            return true;
        }

        return squared <= _maxSnapSquared
            && screen.PixelsFromCursor(point, heightTenthMm) is { } pixels
            && pixels <= _parameters.SnapDistancePx;
    }

    private IEnumerable<Reach> Reached(Mm2 ground) =>
        _network() is { } network ? FromTheNetwork(network, ground).Concat(FromThePlan(ground)) : FromThePlan(ground);

    private IEnumerable<Reach> FromTheNetwork(PublishedRoadNetwork network, Mm2 ground)
    {
        var sections = network.SectionsNear(
            new(ground.X - _reachMm, ground.Z - _reachMm), new(ground.X + _reachMm, ground.Z + _reachMm));
        var last = LastStopOfTheStroke();
        var lastNode = last is { Anchor.Kind: AnchorKind.Node } ? last.Value.Anchor.EntityId : (long?)null;
        var nodes = new SortedSet<long>(sections.SelectMany(id => new[] { network.Section(id).Start, network.Section(id).End }));
        foreach (var node in nodes.Where(id => id != lastNode).Select(network.Node))
        {
            yield return Reach.Itself(NodeCandidate(node));
        }

        foreach (var id in sections)
        {
            if (AxisQueries.ClosestPointOnAxis(ground, [new AxisCandidate(id, network.Axis(id))], _reachMm) is { } foot
                && !IsTheTee(last, id, foot.Position)
                && OnSectionOrNode(network, network.Section(id), foot.Position, lastNode) is { } sticks)
            {
                yield return new(foot.Position, null, sticks);
            }
        }
    }

    // The node or the junction in T of the network the stroke in progress ends on is its last node: no candidate
    // either (rule 11).
    private (Anchor Anchor, Mm2 Point)? LastStopOfTheStroke() =>
        _plan.CurrentPlanStroke is { } current && current.Anchors[^1].Kind != AnchorKind.None
            ? (current.Anchors[^1], current.Points[^1])
            : null;

    // A foot on the section of that junction in T closer than the spacing to it is that same point (r563 m1).
    private bool IsTheTee((Anchor Anchor, Mm2 Point)? last, long section, Mm2 foot) =>
        last is { Anchor: { Kind: AnchorKind.Segment } anchor, Point: var tee }
        && anchor.EntityId == section
        && SquaredDistance(foot, tee) < _spacingSquared;

    // A foot on a section closer than the spacing to one of its nodes is that node, as the evaluator joins it.
    private Candidate? OnSectionOrNode(PublishedRoadNetwork network, PublishedRoadSection section, Mm2 foot, long? lastNode)
    {
        var (start, end) = (network.Node(section.Start), network.Node(section.End));
        var (toStart, toEnd) = (SquaredDistance(foot, start.Position), SquaredDistance(foot, end.Position));
        if (Math.Min(toStart, toEnd) < _spacingSquared)
        {
            var node = toEnd < toStart ? end : start;
            return node.Id == lastNode ? null : NodeCandidate(node);
        }

        var result = new MagnetResult(foot, new Anchor(AnchorKind.Segment, section.Id), MagnetTarget.Section)
        {
            PointIndex = NoPoint,
        };
        return new(result, null, section.Id);
    }

    private static Candidate NodeCandidate(PublishedRoadNode node) => new(
        new MagnetResult(node.Position, new Anchor(AnchorKind.Node, node.Id), MagnetTarget.Node) { PointIndex = NoPoint },
        node.HeightTenthMm,
        node.Id);

    // The strokes of the plan in their order, the one in progress last and without its last point (rule 11).
    private IEnumerable<Reach> FromThePlan(Mm2 ground)
    {
        var strokes = _plan.Strokes;
        var finished = strokes.SelectMany((stroke, i) => new PlanReach(this, stroke, stroke, i, ground).All());
        return _plan.CurrentPlanStroke is { } current
            ? finished.Concat(new PlanReach(this, current, null, strokes.Count, ground) { WithoutLast = true }.All())
            : finished;
    }

    internal static long SquaredDistance(Mm2 first, Mm2 second)
    {
        var (x, z) = ((long)first.X - second.X, (long)first.Z - second.Z);
        return (x * x) + (z * z);
    }

    private static int ToMillimetres(double metres) =>
        checked((int)Math.Round(metres * MillimetresPerMetre, MidpointRounding.AwayFromZero));

    // What the magnet would stick to, with its height for the screen and its order between equals.
    private sealed record Candidate(MagnetResult Result, int? HeightTenthMm, long Order)
    {
        public bool IsNode => Result.Target is MagnetTarget.Node or MagnetTarget.PlanPoint;
    }

    // A candidate is measured where the cursor engages it (a foot) and sticks where it joins (maybe a node).
    private readonly record struct Reach(Mm2 Measured, int? MeasuredHeight, Candidate Sticks)
    {
        public static Reach Itself(Candidate candidate) =>
            new(candidate.Result.Point, candidate.HeightTenthMm, candidate);
    }

    // The points and the spans of one stroke of the plan as candidates.
    private sealed record PlanReach(RoadMagnet Magnet, PlanStroke Stroke, PlanStroke? Finished, int Ordinal, Mm2 Ground)
    {
        public bool WithoutLast { get; init; }

        private int Candidates => WithoutLast ? Stroke.Points.Count - 1 : Stroke.Points.Count;

        public IEnumerable<Reach> All() =>
            Enumerable.Range(0, Candidates).Select(i => Reach.Itself(PointAt(i))).Concat(Feet());

        private IEnumerable<Reach> Feet()
        {
            for (var i = 0; i + 1 < Stroke.Points.Count; i++)
            {
                var axis = AxisOf(i);
                if (AxisQueries.ClosestPointOnAxis(Ground, [new AxisCandidate(i, axis)], Magnet._reachMm) is { } foot
                    && OnSpanOrPoint(i, foot.Position) is { } sticks)
                {
                    yield return new(foot.Position, null, sticks);
                }
            }
        }

        // As on the network: closer than the spacing to a point of its span, the point, unless it is no candidate.
        private Candidate? OnSpanOrPoint(int span, Mm2 foot)
        {
            var (toStart, toEnd) = (SquaredDistance(foot, Stroke.Points[span]), SquaredDistance(foot, Stroke.Points[span + 1]));
            if (Math.Min(toStart, toEnd) >= Magnet._spacingSquared)
            {
                var result = new MagnetResult(foot, default, MagnetTarget.PlanSpan) { Stroke = Finished, PointIndex = NoPoint };
                return new(result, null, OrderOf(span));
            }

            var point = toEnd < toStart ? span + 1 : span;
            return point < Candidates ? PointAt(point) : null;
        }

        private Candidate PointAt(int i) => new(
            new MagnetResult(Stroke.Points[i], default, MagnetTarget.PlanPoint) { Stroke = Finished, PointIndex = i },
            null,
            OrderOf(i));

        private long OrderOf(int i) => ((long)Ordinal << 32) + i;

        private Mm2[] AxisOf(int span)
        {
            var (start, end, sagitta) = (Stroke.Points[span], Stroke.Points[span + 1], Stroke.Spans[span].Primitive.SagittaMm);
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            return vertices;
        }
    }
}
