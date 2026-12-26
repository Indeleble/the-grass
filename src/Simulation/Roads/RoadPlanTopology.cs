using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>What a node of a plan is, once resolved against the network.</summary>
public enum RoadStopKind : byte
{
    /// <summary>A node the plan adds where nothing was.</summary>
    NewNode = 0,

    /// <summary>A node of the network the plan joins.</summary>
    ExistingNode = 1,

    /// <summary>A node the plan adds on an existing section, which it shares: a T or an X.</summary>
    OnSection = 2,
}

/// <summary>A node of a plan section, in the order of its stroke.</summary>
/// <param name="EntityId">The node id for an existing node, the section id for one on a section, else zero.</param>
/// <param name="HeightTenthMm">The height the node takes, if the plan or the network fixes it.</param>
/// <param name="IsJoinedNearby">The stroke was moved onto an existing node near it (roads rule 1).</param>
public readonly record struct RoadStop(
    RoadStopKind Kind, Mm2 Position, long EntityId, int? HeightTenthMm, bool IsJoinedNearby)
{
    /// <summary>Equal for two stops that are the same node of the network once built.</summary>
    public (RoadStopKind Kind, long EntityId, Mm2 Position) Identity =>
        Kind == RoadStopKind.ExistingNode ? (Kind, EntityId, default) : (Kind, EntityId, Position);
}

/// <summary>A section of the plan resolved: its nodes and its axis, which goes through all of them.</summary>
/// <param name="StopVertices">The index in <paramref name="Axis"/> of each stop.</param>
public sealed record RoadSectionTopology(
    ImmutableArray<RoadStop> Stops, ImmutableArray<Mm2> Axis, ImmutableArray<int> StopVertices);

/// <summary>An existing section near a plan section, with its sampled axis.</summary>
internal readonly record struct NearSection(RoadSection Section, ReadOnlyMemory<Mm2> Axis);

/// <summary>
/// Where the nodes of a plan go: its ends, its crossings with the network and with its own other sections,
/// and the nodes it joins on its way (roads rule 1). Pure: it reads the network and the rules and changes nothing.
/// </summary>
public static class RoadPlanTopology
{
    /// <summary>One resolved section per section of the plan, in the same order.</summary>
    public static ImmutableArray<RoadSectionTopology> Resolve(
        RoadPlan plan, IRoadNetworkReader roads, IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(roads);
        ArgumentNullException.ThrowIfNull(rules);

        // Every tie goes to the first section, so they are resolved in an order given by what is drawn: the same
        // nodes, and the same verdict, whatever order the strokes were drawn in (story 074).
        var order = OrderAsDrawn(plan);
        var ordered = new RoadPlan([.. order.Select(i => plan.Sections[i])]);
        var resolved = ResolveInItsOrder(ordered, roads, rules);
        var result = new RoadSectionTopology[resolved.Length];
        for (var i = 0; i < order.Length; i++)
        {
            result[order[i]] = resolved[i];
        }

        return [.. result];
    }

    private static RoadSectionTopology[] ResolveInItsOrder(
        RoadPlan plan, IRoadNetworkReader roads, IRoadRulesReader rules)
    {
        var axes = plan.Sections.Select(section => SampleAxis(section.Stroke)).ToArray();
        var sections = plan.Sections.Select((_, i) => new SectionContext(roads, rules, plan, axes, i)).ToArray();
        // Every end first: the joined ones agree on a stop, and a section passes through those that join it.
        var spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        var stops = PlanEndGroups.Resolve([.. sections.Select(section => new SectionEnds(section))], spacingSquared);

        return [.. sections.Select((section, i) => new SectionResolver(section).Resolve(stops.Ends[i], stops))];
    }

    // The indices of the sections, by their points, arcs and settings. Two that compare equal are the same section.
    private static int[] OrderAsDrawn(RoadPlan plan)
    {
        var keys = plan.Sections.Select(KeyOf).ToArray();
        var order = Enumerable.Range(0, keys.Length).ToArray();
        Array.Sort(order, (first, second) =>
        {
            var compared = keys[first].AsSpan().SequenceCompareTo(keys[second]);
            return compared != 0 ? compared : first.CompareTo(second);
        });

        return order;
    }

    private static long[] KeyOf(RoadPlanSection section)
    {
        var stroke = section.Stroke;
        var points = stroke.Points.ToArray().SelectMany(point => new long[]
        {
            point.Position.X, point.Position.Z, (long)point.Anchor.Kind, point.Anchor.EntityId,
            point.HeightTenthMm ?? long.MinValue,
        });
        var arcs = stroke.Primitives.ToArray().Select(primitive => (long)primitive.SagittaMm);

        return [.. points, .. arcs, section.WidthMm, section.TypeId, (long)section.ProfileMode,
            section.SlopeLimitPpm ?? long.MinValue, section.IsDeck ? 1 : 0];
    }

    /// <summary>The axis of a stroke as the network samples it (ADR-0016 D3).</summary>
    public static Mm2[] SampleAxis(Stroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        var axis = new List<Mm2> { stroke.Points[0].Position };
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var start = stroke.Points[i].Position;
            var end = stroke.Points[i + 1].Position;
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, stroke.Primitives[i].SagittaMm) + 1];
            ArcSampling.WriteVertices(start, end, stroke.Primitives[i].SagittaMm, vertices);
            axis.AddRange(vertices.AsSpan(1));
        }

        return [.. axis];
    }

    /// <summary>
    /// The existing sections that a plan section of this width can cross, join, reuse or touch: none further
    /// than the node spacing or than the half widths of both roads.
    /// </summary>
    internal static List<NearSection> Near(
        IRoadNetworkReader roads, IRoadRulesReader rules, ReadOnlySpan<Mm2> axis, int widthMm)
    {
        var margin = Math.Max(rules.MinNodeSpacingMm, (widthMm + rules.MaxRoadWidthMm + 1) / 2);
        var (minX, minZ, maxX, maxZ) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        foreach (var vertex in axis)
        {
            (minX, minZ) = (Math.Min(minX, vertex.X), Math.Min(minZ, vertex.Z));
            (maxX, maxZ) = (Math.Max(maxX, vertex.X), Math.Max(maxZ, vertex.Z));
        }

        var ids = roads.SectionsNear(new(minX - margin, minZ - margin), new(maxX + margin, maxZ + margin));

        return [.. ids.Select(id => new NearSection(roads.Section(id), roads.Axis(id)))];
    }

    internal static long SquaredDistance(Mm2 first, Mm2 second)
    {
        var x = (long)first.X - second.X;
        var z = (long)first.Z - second.Z;

        return (x * x) + (z * z);
    }

    /// <summary>The point of an axis closest to another one, with its squared distance.</summary>
    internal static AxisPoint ClosestOn(ReadOnlyMemory<Mm2> axis, Mm2 point) =>
        AxisQueries.ClosestPointOnAxis(point, [new AxisCandidate(0, axis)], int.MaxValue)!.Value;
}

/// <summary>
/// The nodes of a resolved plan and the pieces of its sections between them, with the ones that reuse a road
/// and the edges a junction is made of: what the evaluator and the pieces of the plan share (ADR-0016 D8).
/// </summary>
internal sealed class RoadPlanGraph
{
    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly long _spacingSquared;

    // Only looked up, never walked.
    private readonly Dictionary<(RoadStop, RoadStop), int> _pairs = [];

    public RoadPlanGraph(RoadPlan plan, IRoadNetworkReader roads, IRoadRulesReader rules)
    {
        _roads = roads;
        _rules = rules;
        Asked = plan;
        Plan = FootbridgePlan.Normalised(RoadPlanLimits.Clamped(plan, rules), rules);
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        Topology = RoadPlanTopology.Resolve(Plan, roads, rules);
        NewStops = [.. Topology.SelectMany(section => section.Stops).Where(IsNew).DistinctBy(stop => stop.Identity)];
        Reused = [.. Topology.Select((topology, section) =>
            Enumerable.Range(0, topology.Stops.Length - 1).Select(stop => FindReused(section, stop)).ToArray())];
        Pieces = [.. NonReusedPieces()];
        foreach (var (section, stop) in Pieces)
        {
            var pair = PairOf(section, stop);
            _pairs[pair] = _pairs.GetValueOrDefault(pair) + 1;
        }

        Stops = [.. Topology.SelectMany(section => section.Stops)];

        // A ring of fewer than three nodes is no junction: min_ring already rejects it, but it is still drawn.
        var drawn = Pieces.Where(piece => Piece(piece.Section, piece.Stop).Length >= 2).ToList();
        Edges = [.. drawn.Where(piece => !Ring(piece.Section, piece.Stop).Any()).Select(EdgeOf)];
        RingEdges = [.. drawn.Where(piece => Ring(piece.Section, piece.Stop).Any()).Select(EdgeOf)];
    }

    /// <summary>The plan as it was asked for.</summary>
    public RoadPlan Asked { get; }

    /// <summary>The plan within the limits of its types, with its footbridges marked.</summary>
    public RoadPlan Plan { get; }

    public ImmutableArray<RoadSectionTopology> Topology { get; }

    /// <summary>The nodes the plan adds, each once.</summary>
    public IReadOnlyList<RoadStop> NewStops { get; }

    /// <summary>The road of the network each piece of each section is, if it reuses one.</summary>
    public RoadSectionId?[][] Reused { get; }

    /// <summary>The pieces between two stops that reuse no road, section by section.</summary>
    public IReadOnlyList<(int Section, int Stop)> Pieces { get; }

    /// <summary>The stops of every section, in the order of the plan.</summary>
    public IReadOnlyList<RoadStop> Stops { get; }

    /// <summary>The pieces a junction is made of, between normalised stops.</summary>
    public IReadOnlyList<PlanEdge> Edges { get; }

    /// <summary>The pieces with a ring of fewer than three nodes, which no junction is made of, to be drawn.</summary>
    public IReadOnlyList<PlanEdge> RingEdges { get; }

    public ReadOnlyMemory<Mm2> Piece(int section, int stop)
    {
        var topology = Topology[section];
        var from = topology.StopVertices[stop];

        return topology.Axis.AsMemory()[from..(topology.StopVertices[stop + 1] + 1)];
    }

    // A ring needs three nodes: a piece that closes on itself, or that joins two nodes another piece or an
    // existing section already joins, is not buildable (rule 1).
    public IEnumerable<ClassedReason> Ring(int section, int stop)
    {
        var (first, second) = PairOf(section, stop);
        if (first == second)
        {
            return [ClassedReason.NotBuildable(RoadPlanReasons.MinRing, 1)];
        }

        var twice = _pairs[(first, second)] > 1 || JoinedByTheNetwork(first, second);

        return twice ? [ClassedReason.NotBuildable(RoadPlanReasons.MinRing, 2)] : [];
    }

    public RoadStop StopOf((int Section, int Stop) piece) => Topology[piece.Section].Stops[piece.Stop];

    // What a piece can reuse or overlap: a road and a footbridge do neither with each other (rule 9).
    public List<NearSection> NearPiece(int section, ReadOnlyMemory<Mm2> piece) =>
        [.. RoadPlanTopology.Near(_roads, _rules, piece.Span, Plan.Sections[section].WidthMm)
            .Where(near => !FootbridgePlan.AreOnTwoLevels(_rules, Plan.Sections[section].TypeId, near.Section.TypeId))];

    private static bool IsNew(RoadStop stop) => stop.Kind != RoadStopKind.ExistingNode;

    private static RoadStop Normal(RoadStop stop) => RoadPlanJunctions.Normal(stop);

    private PlanEdge EdgeOf((int Section, int Stop) piece) => new(
        piece.Section, Normal(StopOf(piece)), Normal(StopOf(piece with { Stop = piece.Stop + 1 })),
        Piece(piece.Section, piece.Stop), Plan.Sections[piece.Section].WidthMm, Plan.Sections[piece.Section].Stroke,
        Plan.Sections[piece.Section].TypeId, Plan.Sections[piece.Section].IsOfTheNetwork);

    private IEnumerable<(int Section, int Stop)> NonReusedPieces()
    {
        for (var section = 0; section < Topology.Length; section++)
        {
            for (var stop = 0; stop + 1 < Topology[section].Stops.Length; stop++)
            {
                if (Reused[section][stop] is null)
                {
                    yield return (section, stop);
                }
            }
        }
    }

    // An existing section, once the plan splits it, joins each of its nodes to the next one along it.
    private bool JoinedByTheNetwork(RoadStop first, RoadStop second) =>
        RoadPlanTopology.Near(_roads, _rules, [PositionOf(first), PositionOf(second)], 0)
            .Select(near => RoadPlanJunctions.NodesAlong(near, NewStops))
            .Any(nodes => nodes.Zip(nodes.Skip(1)).Any(pair => pair == (first, second) || pair == (second, first)));

    // A normalised existing node keeps only its id.
    private Mm2 PositionOf(RoadStop stop) =>
        stop.Kind == RoadStopKind.ExistingNode ? _roads.Node(new RoadNodeId(stop.EntityId)).Position : stop.Position;

    private (RoadStop, RoadStop) PairOf(int section, int stop)
    {
        var stops = Topology[section].Stops;
        var (first, second) = (Normal(stops[stop]), Normal(stops[stop + 1]));

        return Order(first).CompareTo(Order(second)) <= 0 ? (first, second) : (second, first);
    }

    private static (RoadStopKind, long, int, int) Order(RoadStop stop) =>
        (stop.Kind, stop.EntityId, stop.Position.X, stop.Position.Z);

    // Along an existing road, with every point closer to its axis than the spacing, the piece is that road, unless it
    // is a branch that leaves it.
    private RoadSectionId? FindReused(int section, int stop)
    {
        var piece = Piece(section, stop);
        if (piece.Length < 2)
        {
            return null;
        }

        var points = Probes(piece);
        var reused = NearPiece(section, piece).FirstOrDefault(near => points.All(point =>
            RoadPlanTopology.ClosestOn(near.Axis, point).SquaredDistanceMm2 < _spacingSquared)
            && !IsABranchOf(near, section, stop));

        return reused.Axis.IsEmpty ? null : reused.Section.Id;
    }

    // [PREGUNTA: aplicada la recomendada] A piece that leaves a junction with that road by an angle a junction allows
    // is not along it, however close to it its other end stays (story 079b-5). With both ends on the road it is.
    private bool IsABranchOf(NearSection near, int section, int stop)
    {
        var (start, end) = (Topology[section].Stops[stop], Topology[section].Stops[stop + 1]);
        var startsOnIt = RoadPlanChecks.Shares(start, near.Section);
        if (startsOnIt == RoadPlanChecks.Shares(end, near.Section))
        {
            return false;
        }

        var node = startsOnIt ? start : end;
        var axis = Piece(section, stop).ToArray();
        if (!startsOnIt)
        {
            Array.Reverse(axis);
        }

        var planned = Plan.Sections[section];
        var leaving = AxisBranch.Of(0, axis, planned.WidthMm, AxisBranch.StopsOf(planned.Stroke));
        var stopsOfTheRoad = AxisBranch.StopsOf(near.Section.Stroke);

        return WaysAlong(near, node)
            .Select(way => AxisBranch.Of(1, way, near.Section.WidthMm, stopsOfTheRoad))
            .All(way => _rules.JunctionLimits.CheckAngles(node.Position, [leaving, way]) is null);
    }

    // The axis of a road from a node on it: one way from each of its ends, both from its middle.
    private static IEnumerable<Mm2[]> WaysAlong(NearSection near, RoadStop node)
    {
        var axis = near.Axis.ToArray();
        if (node.Kind == RoadStopKind.OnSection)
        {
            var along = AxisWalk.AlongOf(near.Axis, node.Position);
            yield return AxisWalk.Between(axis, node.Position, along, axis[^1], long.MaxValue);
            yield return [.. AxisWalk.Between(axis, axis[0], 0, node.Position, along).Reverse()];
            yield break;
        }

        if (node.EntityId == near.Section.Start.Value)
        {
            yield return axis;
        }

        if (node.EntityId == near.Section.End.Value)
        {
            yield return [.. axis.Reverse()];
        }
    }

    private static List<Mm2> Probes(ReadOnlyMemory<Mm2> piece)
    {
        var vertices = piece.Span;
        var probes = new List<Mm2> { vertices[0] };
        for (var i = 1; i < vertices.Length; i++)
        {
            var (from, to) = (vertices[i - 1], vertices[i]);
            probes.Add(new((int)(((long)from.X + to.X) / 2), (int)(((long)from.Z + to.Z) / 2)));
            probes.Add(to);
        }

        return probes;
    }
}
