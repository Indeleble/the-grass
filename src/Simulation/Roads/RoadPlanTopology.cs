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

        return [.. plan.Sections.Select((section, i) => new SectionResolver(roads, rules, section, axes, i).Resolve())];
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
    private readonly long _spacingSquared;
    private readonly Stroke _stroke;
    private readonly Mm2[] _axis;
    private readonly List<NearSection> _near;
    private readonly IEnumerable<Mm2[]> _otherAxes;
    private readonly List<NearSection> _onItsLevel;
    private readonly List<NearSection> _withNodesToJoin;

    /// <param name="planAxes">The sampled axes of every section of the plan, this one at <paramref name="index"/>.</param>
    public SectionResolver(
        IRoadNetworkReader roads, IRoadRulesReader rules, RoadPlanSection section, Mm2[][] planAxes, int index)
    {
        _roads = roads;
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        _stroke = section.Stroke;
        _axis = planAxes[index];
        _near = RoadPlanTopology.Near(roads, rules, _axis, section.WidthMm);
        _otherAxes = planAxes.Where((_, other) => other != index);
        _onItsLevel = [.. _near.Where(near => !FootbridgePlan.AreOnTwoLevels(rules, section.TypeId, near.Section.TypeId))];
        // A road joins the end of a footbridge it passes by; a footbridge passes over the nodes of a road.
        _withNodesToJoin = section.TypeId == rules.Footbridge?.TypeId ? _onItsLevel : _near;
    }

    public RoadSectionTopology Resolve()
    {
        var start = ResolveEnd(_stroke.Points[0]);
        var end = ResolveEnd(_stroke.Points[^1]);
        var interior = PassedNodes(start, end).Concat(Crossings()).Concat(PlanCrossings())
            .OrderBy(stop => stop.Chord)
            .ThenBy(stop => stop.FromChordStart)
            .ThenBy(stop => stop.Stop.Kind)
            .ThenBy(stop => stop.Stop.EntityId)
            .DistinctBy(stop => stop.Stop.Identity)
            .Where(stop => !IsTheEnd(stop.Stop, start) && !IsTheEnd(stop.Stop, end))
            .ToList();

        return Build(start, interior, end);
    }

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

        return new(RoadStopKind.NewNode, point.Position, 0, point.HeightTenthMm, false);
    }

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
        var length = RoadPlanTopology.ClosestOn(near.Axis, near.Axis.Span[^1]).LengthAlongMm;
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
    private IEnumerable<InteriorStop> PlanCrossings()
    {
        foreach (var other in _otherAxes)
        {
            for (var i = 0; i + 1 < _axis.Length; i++)
            {
                for (var j = 0; j + 1 < other.Length; j++)
                {
                    var point = SameFromEitherSide(_axis[i], _axis[i + 1], other[j], other[j + 1]);
                    if (point is { } at && at != _axis[0] && at != _axis[^1] && !IsOnTheNetwork(at))
                    {
                        var stop = new RoadStop(RoadStopKind.NewNode, at, 0, null, false);
                        yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], at), stop);
                    }
                }
            }
        }
    }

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
