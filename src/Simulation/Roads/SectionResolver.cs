using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>Resolves the nodes of one plan section: its ends and the stops along it.</summary>
internal sealed class SectionResolver
{
    private readonly SectionContext _section;
    private readonly IRoadNetworkReader _roads;
    private readonly long _spacingSquared;
    private readonly Mm2[] _axis;
    private readonly List<NearSection> _withNodesToJoin;

    public SectionResolver(SectionContext section)
    {
        _section = section;
        _roads = section.Roads;
        _spacingSquared = section.SpacingSquared;
        _axis = section.Axis;
        // A road joins the end of a footbridge it passes by; a footbridge passes over the nodes of a road.
        _withNodesToJoin = section.Section.TypeId == section.Rules.Footbridge?.TypeId ? section.OnItsLevel : section.Near;
    }

    /// <param name="ends">The stops of the two ends of this section.</param>
    /// <param name="plan">The ends of every section of the plan, with those joined to each other.</param>
    public RoadSectionTopology Resolve((RoadStop Start, RoadStop End) ends, PlanEndStops plan)
    {
        var (start, end) = ends;
        var ordered = PassedNodes().Concat(Crossings()).Concat(PlanCrossings(plan.Meetings)).Concat(SelfCrossings())
            .Concat(JoinedEnds(plan.Joins))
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

    // A stroke that passes closer than the spacing to a node, without ending there, joins it (rule 1).
    private IEnumerable<InteriorStop> PassedNodes()
    {
        var nodes = _withNodesToJoin.SelectMany(near => new[] { near.Section.Start, near.Section.End }).Distinct().Order();
        foreach (var id in nodes)
        {
            var node = _roads.Node(id);
            var (chord, foot) = ClosestChord(node.Position);
            var isEnd = foot == _axis[0] || foot == _axis[^1];
            if (!isEnd && RoadPlanTopology.SquaredDistance(foot, node.Position) < _spacingSquared)
            {
                yield return new(chord, RoadPlanTopology.SquaredDistance(_axis[chord], foot), SectionContext.Existing(node, true));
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
        foreach (var near in _section.OnItsLevel)
        {
            for (var i = 0; i + 1 < _axis.Length; i++)
            {
                foreach (var point in CrossingsWith(near.Axis, _axis[i], _axis[i + 1]))
                {
                    if (point != _axis[0] && point != _axis[^1])
                    {
                        yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], point), _section.OnSectionOrNode(near, point));
                    }
                }
            }
        }
    }

    // Two sections of the plan that cross share a new node there, worked out the same from either of them.
    private IEnumerable<InteriorStop> PlanCrossings(IReadOnlyList<PlanEndJoin> meetings) =>
        Enumerable.Range(0, _section.PlanAxes.Length).Where(other => other != _section.Index)
            .SelectMany(other => PlanCrossingsWith(other, meetings));

    private IEnumerable<InteriorStop> PlanCrossingsWith(int otherIndex, IReadOnlyList<PlanEndJoin> meetings)
    {
        var other = _section.PlanAxes[otherIndex];
        foreach (var (i, j) in ChordsThatMayMeet(otherIndex))
        {
            var point = SameFromEitherSide(_axis[i], _axis[i + 1], other[j], other[j + 1]);
            if (point is { } at && at != _axis[0] && at != _axis[^1] && !IsOnTheNetwork(at)
                && !IsAJoinedEnd(at, otherIndex, meetings))
            {
                var stop = new RoadStop(RoadStopKind.NewNode, at, 0, null, false);
                yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], at), stop);
            }
        }
    }

    // The chords of this section and of another one whose boxes meet, in order: any others do not cross. A stroke is
    // split into many sections (story 079), and most of them are away from each other.
    private IEnumerable<(int Chord, int Other)> ChordsThatMayMeet(int otherIndex)
    {
        var (other, box) = (_section.PlanAxes[otherIndex], _section.PlanBoxes[otherIndex]);
        if (!_section.PlanBoxes[_section.Index].Meets(box))
        {
            yield break;
        }

        for (var i = 0; i + 1 < _axis.Length; i++)
        {
            var chord = AxisBox.Of(_axis[i], _axis[i + 1]);
            for (var j = 0; j + 1 < other.Length && chord.Meets(box); j++)
            {
                if (chord.Meets(AxisBox.Of(other[j], other[j + 1])))
                {
                    yield return (i, j);
                }
            }
        }
    }

    // Where two sections meet at a joined end is their only junction there: a crossing of the two closer than the
    // spacing, as a stroke that crosses and ends just past, is that same end (as IsTheEnd on the network).
    private bool IsAJoinedEnd(Mm2 crossing, int other, IReadOnlyList<PlanEndJoin> meetings) =>
        meetings.Any(join => join.IsBetween(_section.Index, other)
            && RoadPlanTopology.SquaredDistance(crossing, join.Foot) < _spacingSquared);

    // The ends of other sections joined onto this one are new nodes it passes through (rule 11, «Unión de extremos»).
    private IEnumerable<InteriorStop> JoinedEnds(IReadOnlyList<PlanEndJoin> joins) =>
        joins.Where(join => join.Touched == _section.Index).Select(join =>
        {
            var (chord, _) = ClosestChord(join.Foot);
            var stop = new RoadStop(RoadStopKind.NewNode, join.Foot, 0, null, false);
            return new InteriorStop(chord, RoadPlanTopology.SquaredDistance(_axis[chord], join.Foot), stop);
        });

    // A section that crosses itself passes twice through a new node there, once on each chord, also when it
    // crosses exactly through one of its vertices (CA-H082-2). Two chords in a row share a vertex, and so do the
    // first and the last of a closed section: they do not cross. Nor does a stroke that only touches itself at a
    // vertex, as one turning back onto its line: it bends there (r434 n1, n2), and self_overlap rejects it.
    private IEnumerable<InteriorStop> SelfCrossings()
    {
        for (var i = 0; i + 1 < _axis.Length; i++)
        {
            for (var j = i + 2; j + 1 < _axis.Length; j++)
            {
                var point = SameFromEitherSide(_axis[i], _axis[i + 1], _axis[j], _axis[j + 1]);
                if (point is { } at && at != _axis[0] && at != _axis[^1] && PassesAcross(at, i, j) && !IsOnTheNetwork(at))
                {
                    var stop = new RoadStop(RoadStopKind.NewNode, at, 0, null, false);
                    yield return new(i, RoadPlanTopology.SquaredDistance(_axis[i], at), stop);
                    yield return new(j, RoadPlanTopology.SquaredDistance(_axis[j], at), stop);
                }
            }
        }
    }

    // Two chords that cross between their ends always pass across (the point is rounded there, so it is not looked
    // at again). At a vertex, each pass goes from the axis just before it to just after: the ends of its chord, or
    // the vertices on either side of the one it is; the second goes from one side of the first to the other.
    private bool PassesAcross(Mm2 point, int first, int second) =>
        (!IsAVertexOf(point, first) && !IsAVertexOf(point, second))
        || Predicates.Crosses(point, AroundOnChord(point, first), AroundOnChord(point, second));

    private bool IsAVertexOf(Mm2 point, int chord) => point == _axis[chord] || point == _axis[chord + 1];

    private (Mm2 Before, Mm2 After) AroundOnChord(Mm2 point, int chord) =>
        point == _axis[chord] ? (_axis[chord - 1], _axis[chord + 1])
        : point == _axis[chord + 1] ? (_axis[chord], _axis[chord + 2])
        : (_axis[chord], _axis[chord + 1]);

    // There the node is the one on the existing section, which both sections share.
    private bool IsOnTheNetwork(Mm2 point) =>
        _section.Near.Any(near => RoadPlanTopology.ClosestOn(near.Axis, point).SquaredDistanceMm2 == 0);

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
