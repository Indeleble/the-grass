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

        var axes = plan.Sections.Select(section => SampleAxis(section.Stroke)).ToArray();
        var resolvers = plan.Sections.Select((_, i) => new SectionResolver(roads, rules, plan, axes, i)).ToArray();
        // Every end first: a section passes through the ends of the others that join it.
        var joins = resolvers.SelectMany(resolver => resolver.PlanJoins).ToList();

        return [.. resolvers.Select(resolver => resolver.Resolve(joins))];
    }

    /// <summary>The axis of a stroke as the network samples it (ADR-0016 D3).</summary>
    internal static Mm2[] SampleAxis(Stroke stroke)
    {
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

/// <summary>Resolves the nodes of one plan section.</summary>
internal sealed class SectionResolver
{
    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly long _spacingSquared;
    private readonly RoadPlan _plan;
    private readonly int _index;
    private readonly Stroke _stroke;
    private readonly int _widthMm;
    private readonly Mm2[] _axis;
    private readonly Mm2[][] _planAxes;
    private readonly List<NearSection> _near;
    private readonly List<NearSection> _onItsLevel;
    private readonly List<NearSection> _withNodesToJoin;
    private readonly List<PlanEndJoin> _planJoins = [];
    private readonly RoadStop _start;
    private readonly RoadStop _end;
    private readonly (bool OnThePlan, long Id)? _roadOfTheStart;

    /// <param name="planAxes">The sampled axes of every section of the plan, this one at <paramref name="index"/>.</param>
    public SectionResolver(IRoadNetworkReader roads, IRoadRulesReader rules, RoadPlan plan, Mm2[][] planAxes, int index)
    {
        var section = plan.Sections[index];
        _roads = roads;
        _rules = rules;
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        _plan = plan;
        _index = index;
        _stroke = section.Stroke;
        _widthMm = section.WidthMm;
        _axis = planAxes[index];
        _planAxes = planAxes;
        _near = RoadPlanTopology.Near(roads, rules, _axis, section.WidthMm);
        _onItsLevel = [.. _near.Where(near => !FootbridgePlan.AreOnTwoLevels(rules, section.TypeId, near.Section.TypeId))];
        // A road joins the end of a footbridge it passes by; a footbridge passes over the nodes of a road.
        _withNodesToJoin = section.TypeId == rules.Footbridge?.TypeId ? _onItsLevel : _near;
        _start = ResolveEnd(_stroke.Points[0]);
        _roadOfTheStart = _start.Kind == RoadStopKind.OnSection ? (false, _start.EntityId)
            : _planJoins.Count > 0 ? (true, _planJoins[0].Touched) : null;
        _end = ResolveEnd(_stroke.Points[^1]);
    }

    /// <summary>The ends of this section moved onto other sections of the plan, which pass through them.</summary>
    public IReadOnlyList<PlanEndJoin> PlanJoins => _planJoins;

    /// <param name="joins">The ends of every section of the plan joined onto another one.</param>
    public RoadSectionTopology Resolve(IReadOnlyList<PlanEndJoin> joins)
    {
        var (start, end) = (_start, _end);
        var ordered = PassedNodes(start, end).Concat(Crossings()).Concat(PlanCrossings(joins)).Concat(SelfCrossings())
            .Concat(JoinedEnds(joins))
            .OrderBy(stop => stop.Chord)
            .ThenBy(stop => stop.FromChordStart)
            .ThenBy(stop => stop.Stop.Kind)
            .ThenBy(stop => stop.Stop.EntityId);
        var interior = WithoutRepeats(ordered)
            .Where(stop => !IsTheEnd(stop.Stop, start) && !IsTheEnd(stop.Stop, end))
            .ToList();

        return Build(start, interior, end);
    }

    // A node of the network is joined once. A new node is passed as many times as the axis goes through it,
    // but one found twice with no axis between, from a crossing just on a vertex, is one pass.
    private List<InteriorStop> WithoutRepeats(IEnumerable<InteriorStop> ordered)
    {
        var kept = new List<InteriorStop>();
        var joined = new HashSet<(RoadStopKind, long, Mm2)>();
        foreach (var stop in ordered)
        {
            var isRepeat = stop.Stop.Kind == RoadStopKind.NewNode
                ? kept.Count > 0 && IsTheSamePass(kept[^1], stop)
                : !joined.Add(stop.Stop.Identity);
            if (!isRepeat)
            {
                kept.Add(stop);
            }
        }

        return kept;
    }

    private bool IsTheSamePass(InteriorStop previous, InteriorStop next) =>
        previous.Stop.Identity == next.Stop.Identity
        && (previous.Chord == next.Chord || (next.Chord == previous.Chord + 1 && next.Stop.Position == _axis[next.Chord]));

    // An end on a section is its only junction there: a crossing with that section closer than the spacing,
    // from rounding the axis to millimetres, is that same end (rule 1).
    private bool IsTheEnd(RoadStop stop, RoadStop end) =>
        stop.Identity == end.Identity
        || (stop.Kind == RoadStopKind.OnSection && end.Kind == RoadStopKind.OnSection && stop.EntityId == end.EntityId
            && RoadPlanTopology.SquaredDistance(stop.Position, end.Position) < _spacingSquared);

    private RoadStop ResolveEnd(StrokePoint point)
    {
        switch (point.Anchor.Kind)
        {
            case AnchorKind.Node:
                return Existing(_roads.Node(new RoadNodeId(point.Anchor.EntityId)), isJoinedNearby: false);
            case AnchorKind.Segment:
                var id = new RoadSectionId(point.Anchor.EntityId);
                var anchored = new NearSection(_roads.Section(id), _roads.Axis(id));
                return OnSectionOrNode(anchored, RoadPlanTopology.ClosestOn(anchored.Axis, point.Position).Position);
        }

        // Without the magnet, an end exactly on an axis joins it too (ADR-0016 D10).
        foreach (var near in _near)
        {
            if (RoadPlanTopology.ClosestOn(near.Axis, point.Position).SquaredDistanceMm2 == 0)
            {
                return OnSectionOrNode(near, point.Position);
            }
        }

        return TouchedEnd(point);
    }

    // An end whose surface touches another road joins it at its foot (rule 11, «Unión de extremos»; ADR-0016 D10,
    // note of 2026-12-21). [PREGUNTA: aplicada la recomendada] The network before the plan, as the magnet.
    // A foot closer than the spacing to a node of that road is left there unjoined, where the spacing rejects it
    // (CU-21: the rule of the node).
    private RoadStop TouchedEnd(StrokePoint point)
    {
        if (RoadPlanEndJoins.OnTheNetwork(_onItsLevel, point.Position, _widthMm) is { } road
            && IsNotTheRoadOfTheStart((false, road.Road.Section.Id.Value)))
        {
            var (start, end) = (_roads.Node(road.Road.Section.Start), _roads.Node(road.Road.Section.End));
            return IsCloseToAny(road.Foot, [start.Position, end.Position])
                ? NewNode(road.Foot, point)
                : new(RoadStopKind.OnSection, road.Foot, road.Road.Section.Id.Value, HeightAt(road.Road, road.Foot, start, end), false);
        }

        if (RoadPlanEndJoins.OnThePlan(_plan, _planAxes, _index, _rules, point.Position) is { } other
            && IsNotTheRoadOfTheStart((true, other.Section)))
        {
            var ends = new[] { _planAxes[other.Section][0], _planAxes[other.Section][^1] };
            if (!IsCloseToAny(other.Foot, ends))
            {
                _planJoins.Add(new(_index, other.Section, other.Foot));
            }

            return NewNode(other.Foot, point);
        }

        return NewNode(point.Position, point);
    }

    // [PREGUNTA: aplicada la recomendada] A single chord whose two ends touch the same road runs along it: moving
    // both onto its axis would lay the stroke on the road, reused, instead of rejecting it. Only its start joins,
    // and the junction angle rejects the grazing arrival (CU-21).
    private bool IsNotTheRoadOfTheStart((bool OnThePlan, long Id) road) =>
        _axis.Length > 2 || _roadOfTheStart != road;

    private bool IsCloseToAny(Mm2 point, Mm2[] nodes) =>
        nodes.Any(node => RoadPlanTopology.SquaredDistance(point, node) < _spacingSquared);

    private static RoadStop NewNode(Mm2 at, StrokePoint point) =>
        new(RoadStopKind.NewNode, at, 0, point.HeightTenthMm, false);

    // A junction on a section closer than the spacing to one of its nodes is made at that node (rule 1).
    private RoadStop OnSectionOrNode(NearSection near, Mm2 at)
    {
        var start = _roads.Node(near.Section.Start);
        var end = _roads.Node(near.Section.End);
        var toStart = RoadPlanTopology.SquaredDistance(at, start.Position);
        var toEnd = RoadPlanTopology.SquaredDistance(at, end.Position);
        if (Math.Min(toStart, toEnd) < _spacingSquared)
        {
            return Existing(toEnd < toStart ? end : start, isJoinedNearby: true);
        }

        return new(RoadStopKind.OnSection, at, near.Section.Id.Value, HeightAt(near, at, start, end), false);
    }

    // [PREGUNTA: aplicada la recomendada] Along the axis, between the heights of the two nodes of the section:
    // the profile of a section that follows the terrain belongs to stories 006 and 007.
    private static int HeightAt(NearSection near, Mm2 at, RoadNode start, RoadNode end)
    {
        var along = RoadPlanTopology.ClosestOn(near.Axis, at).LengthAlongMm;
        // Walked, as the split measures it (SplitSectionHandler): its end may lie where it passed before.
        var length = AxisWalk.LengthOf(near.Axis.Span);
        var rise = Exact.Rounded((Int128)((long)end.HeightTenthMm - start.HeightTenthMm) * along, length);

        return Exact.ToGrid(start.HeightTenthMm + rise);
    }

    private static RoadStop Existing(RoadNode node, bool isJoinedNearby) =>
        new(RoadStopKind.ExistingNode, node.Position, node.Id.Value, node.HeightTenthMm, isJoinedNearby);

    // A stroke that passes closer than the spacing to a node, without ending there, joins it (rule 1).
    private IEnumerable<InteriorStop> PassedNodes(RoadStop start, RoadStop end)
    {
        var nodes = _withNodesToJoin.SelectMany(near => new[] { near.Section.Start, near.Section.End }).Distinct().Order();
        foreach (var id in nodes)
        {
            var node = _roads.Node(id);
            var (chord, foot) = ClosestChord(node.Position);
            var isEnd = foot == _axis[0] || foot == _axis[^1];
            if (!isEnd && RoadPlanTopology.SquaredDistance(foot, node.Position) < _spacingSquared)
            {
                yield return new(chord, RoadPlanTopology.SquaredDistance(_axis[chord], foot), Existing(node, true));
            }
        }
    }

    private (int Chord, Mm2 Foot) ClosestChord(Mm2 point)
    {
        var best = (Chord: 0, Foot: _axis[0], Squared: long.MaxValue);
        for (var i = 0; i + 1 < _axis.Length; i++)
        {
            var found = RoadPlanTopology.ClosestOn(_axis.AsMemory(i, 2), point);
            if (found.SquaredDistanceMm2 < best.Squared)
            {
                best = (i, found.Position, found.SquaredDistanceMm2);
            }
        }

        return (best.Chord, best.Foot);
    }

    // A road and a footbridge that cross away from their ends pass one over the other (rule 9).
    private IEnumerable<InteriorStop> Crossings()
    {
        foreach (var near in _onItsLevel)
        {
            for (var i = 0; i + 1 < _axis.Length; i++)
            {
                foreach (var point in CrossingsWith(near.Axis, _axis[i], _axis[i + 1]))
                {
                    if (point != _axis[0] && point != _axis[^1])
                    {
                        yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], point), OnSectionOrNode(near, point));
                    }
                }
            }
        }
    }

    // Two sections of the plan that cross share a new node there, worked out the same from either of them.
    private IEnumerable<InteriorStop> PlanCrossings(IReadOnlyList<PlanEndJoin> joins) =>
        Enumerable.Range(0, _planAxes.Length).Where(other => other != _index)
            .SelectMany(other => PlanCrossingsWith(other, joins));

    private IEnumerable<InteriorStop> PlanCrossingsWith(int otherIndex, IReadOnlyList<PlanEndJoin> joins)
    {
        var other = _planAxes[otherIndex];
        for (var i = 0; i + 1 < _axis.Length; i++)
        {
            for (var j = 0; j + 1 < other.Length; j++)
            {
                var point = SameFromEitherSide(_axis[i], _axis[i + 1], other[j], other[j + 1]);
                if (point is { } at && at != _axis[0] && at != _axis[^1] && !IsOnTheNetwork(at)
                    && !IsAJoinedEnd(at, otherIndex, joins))
                {
                    var stop = new RoadStop(RoadStopKind.NewNode, at, 0, null, false);
                    yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], at), stop);
                }
            }
        }
    }

    // An end joined onto another section is their only junction there: a crossing of the two closer than the
    // spacing, as a stroke that crosses and ends just past, is that same end (as IsTheEnd on the network).
    private bool IsAJoinedEnd(Mm2 crossing, int other, IReadOnlyList<PlanEndJoin> joins) =>
        joins.Any(join => join.IsBetween(_index, other)
            && RoadPlanTopology.SquaredDistance(crossing, join.Foot) < _spacingSquared);

    // The ends of other sections joined onto this one are new nodes it passes through (rule 11, «Unión de extremos»).
    private IEnumerable<InteriorStop> JoinedEnds(IReadOnlyList<PlanEndJoin> joins) =>
        joins.Where(join => join.Touched == _index).Select(join =>
        {
            var (chord, _) = ClosestChord(join.Foot);
            var stop = new RoadStop(RoadStopKind.NewNode, join.Foot, 0, null, false);
            return new InteriorStop(chord, RoadPlanTopology.SquaredDistance(_axis[chord], join.Foot), stop);
        });

    // A section that crosses itself passes twice through a new node there, once on each chord. Two chords in a
    // row share a vertex, and so do the first and the last of a closed section: they do not cross. Nor does a
    // stroke that only touches itself at a vertex, as one turning back onto its line: it bends there (r434 n1, n2).
    // [PREGUNTA: aplicada la recomendada] So a stroke crossing itself exactly through one of its vertices makes
    // no node there either.
    private IEnumerable<InteriorStop> SelfCrossings()
    {
        for (var i = 0; i + 1 < _axis.Length; i++)
        {
            for (var j = i + 2; j + 1 < _axis.Length; j++)
            {
                var point = SameFromEitherSide(_axis[i], _axis[i + 1], _axis[j], _axis[j + 1]);
                if (point is { } at && IsWithinBoth(at, i, j) && !IsOnTheNetwork(at))
                {
                    var stop = new RoadStop(RoadStopKind.NewNode, at, 0, null, false);
                    yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], at), stop);
                    yield return new(j, RoadPlanTopology.SquaredDistance(_axis[j], at), stop);
                }
            }
        }
    }

    private bool IsWithinBoth(Mm2 point, int first, int second) =>
        point != _axis[first] && point != _axis[first + 1] && point != _axis[second] && point != _axis[second + 1];

    // There the node is the one on the existing section, which both sections share.
    private bool IsOnTheNetwork(Mm2 point) =>
        _near.Any(near => RoadPlanTopology.ClosestOn(near.Axis, point).SquaredDistanceMm2 == 0);

    // The rounding of the crossing depends on the order of the chords and of their ends: both canonical.
    private static Mm2? SameFromEitherSide(Mm2 p, Mm2 q, Mm2 a, Mm2 b)
    {
        var first = Ordered(p, q);
        var second = Ordered(a, b);
        if (Key(second).CompareTo(Key(first)) < 0)
        {
            (first, second) = (second, first);
        }

        return Crossing(first.From, first.To, second.From, second.To);

        static (Mm2 From, Mm2 To) Ordered(Mm2 from, Mm2 to) =>
            (from.X, from.Z).CompareTo((to.X, to.Z)) <= 0 ? (from, to) : (to, from);

        static (int, int, int, int) Key((Mm2 From, Mm2 To) chord) =>
            (chord.From.X, chord.From.Z, chord.To.X, chord.To.Z);
    }

    private static List<Mm2> CrossingsWith(ReadOnlyMemory<Mm2> other, Mm2 start, Mm2 end)
    {
        var points = new List<Mm2>();
        var axis = other.Span;
        for (var j = 0; j + 1 < axis.Length; j++)
        {
            if (Crossing(start, end, axis[j], axis[j + 1]) is { } point)
            {
                points.Add(point);
            }
        }

        return points;
    }

    // Whether two chords meet, decided in exact integers; collinear chords never cross (they overlap or not).
    private static Mm2? Crossing(Mm2 p, Mm2 q, Mm2 a, Mm2 b)
    {
        var (pqa, pqb) = (Predicates.Orientation(p, q, a), Predicates.Orientation(p, q, b));
        var (abp, abq) = (Predicates.Orientation(a, b, p), Predicates.Orientation(a, b, q));
        if ((pqa == 0 && pqb == 0) || pqa * pqb > 0 || abp * abq > 0)
        {
            return null;
        }

        var denominator = Cross((long)q.X - p.X, (long)q.Z - p.Z, (long)b.X - a.X, (long)b.Z - a.Z);
        var numerator = Cross((long)a.X - p.X, (long)a.Z - p.Z, (long)b.X - a.X, (long)b.Z - a.Z);

        return new(Along(p.X, q.X, numerator, denominator), Along(p.Z, q.Z, numerator, denominator));
    }

    private static long Cross(long firstX, long firstZ, long secondX, long secondZ) =>
        (firstX * secondZ) - (firstZ * secondX);

    private static int Along(int from, int to, long numerator, long denominator) =>
        Exact.ToGrid(Exact.Rounded(((Int128)from * denominator) + ((Int128)((long)to - from) * numerator), denominator));

    // The axis goes through every stop, so a stroke moved onto a node passes through it.
    private RoadSectionTopology Build(RoadStop start, List<InteriorStop> interior, RoadStop end)
    {
        var vertices = new List<Mm2>();
        var stopVertices = new List<int>();
        var stops = new List<RoadStop>();
        AddStop(start);
        for (var chord = 0; chord + 1 < _axis.Length; chord++)
        {
            if (chord > 0)
            {
                AddVertex(_axis[chord]);
            }

            foreach (var stop in interior.Where(stop => stop.Chord == chord))
            {
                AddStop(stop.Stop);
            }
        }

        AddStop(end);
        return new([.. stops], [.. vertices], [.. stopVertices]);

        void AddStop(RoadStop stop)
        {
            AddVertex(stop.Position);
            stops.Add(stop);
            stopVertices.Add(vertices.Count - 1);
        }

        void AddVertex(Mm2 vertex)
        {
            if (vertices.Count == 0 || vertices[^1] != vertex)
            {
                vertices.Add(vertex);
            }
        }
    }

    private readonly record struct InteriorStop(int Chord, long FromChordStart, RoadStop Stop);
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
        Piece(piece.Section, piece.Stop), Plan.Sections[piece.Section].WidthMm, Plan.Sections[piece.Section].Stroke);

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

    // Along an existing road, with every point closer to its axis than the spacing, the piece is that road.
    private RoadSectionId? FindReused(int section, int stop)
    {
        var piece = Piece(section, stop);
        if (piece.Length < 2)
        {
            return null;
        }

        var points = Probes(piece);
        var reused = NearPiece(section, piece).FirstOrDefault(near => points.All(point =>
            RoadPlanTopology.ClosestOn(near.Axis, point).SquaredDistanceMm2 < _spacingSquared));

        return reused.Axis.IsEmpty ? null : reused.Section.Id;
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
