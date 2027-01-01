using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Which pieces of a resolved plan go along a road of the network, and so are that road and cost nothing (rule 11,
/// «Uniones especiales»). Pure.
/// </summary>
internal sealed class RoadReuse
{
    private readonly RoadPlanGraph _graph;
    private readonly IRoadRulesReader _rules;
    private readonly long _spacingSquared;

    private readonly List<PlanPiece> _pieces = [];
    private readonly RoadSectionId?[][] _roads;

    // Only looked up, never walked.
    private readonly Dictionary<RoadStop, List<PlanPiece>> _piecesAt = [];
    private readonly Dictionary<(PlanPiece Piece, RoadSectionId Road), bool> _branches = [];

    private RoadReuse(RoadPlanGraph graph, IRoadRulesReader rules)
    {
        _graph = graph;
        _rules = rules;
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        _roads = [.. graph.Topology.Select(topology => new RoadSectionId?[topology.Stops.Length - 1])];
        for (var section = 0; section < graph.Topology.Length; section++)
        {
            for (var stop = 0; stop + 1 < graph.Topology[section].Stops.Length; stop++)
            {
                AddToItsNodes(new(section, stop));
            }
        }
    }

    /// <summary>
    /// The road each piece of each section is, if any. Along an existing road, with every point closer to its axis than
    /// the spacing, a piece is that road, unless it is a branch that leaves it or what goes on from it would be built
    /// loose.
    /// </summary>
    /// <param name="graph">The plan, with its topology already resolved: only that and its pieces are read.</param>
    public static RoadSectionId?[][] Of(RoadPlanGraph graph, IRoadRulesReader rules)
    {
        var reuse = new RoadReuse(graph, rules);
        foreach (var piece in reuse._pieces)
        {
            reuse._roads[piece.Section][piece.Stop] = reuse.RoadOf(piece);
        }

        reuse.BuildWhatHoldsALooseRest();

        return reuse._roads;
    }

    private RoadSectionId? RoadOf(PlanPiece piece)
    {
        var reused = _graph.NearPiece(piece.Section, AxisOf(piece))
            .FirstOrDefault(near => StaysBeside(near, piece) && !IsOfABranch(near, piece));

        return reused.Axis.IsEmpty ? null : reused.Section.Id;
    }

    // [PREGUNTA: aplicada la recomendada] The nodes of a reused piece are not built, so a piece built from one of them
    // would start in the middle of nowhere: the reused one is then built too, and the rules of any road say whether it
    // can be. All those of a round are found before any is changed, so the order of the pieces does not matter.
    private void BuildWhatHoldsALooseRest()
    {
        List<PlanPiece> holding;
        do
        {
            holding = [.. _pieces.Where(piece => IsReused(piece) && (LeavesARestLoose(StartOf(piece)) || LeavesARestLoose(EndOf(piece))))];
            foreach (var piece in holding)
            {
                _roads[piece.Section][piece.Stop] = null;
            }
        }
        while (holding.Count > 0);
    }

    private bool LeavesARestLoose(RoadStop stop)
    {
        var node = Normal(stop);

        return node.Kind == RoadStopKind.NewNode && _piecesAt[node].Exists(piece => !IsReused(piece)) && !ReachesTheNetwork(node);
    }

    // Whether what is built from a new node joins the network beside it: through pieces that stay beside a road.
    private bool ReachesTheNetwork(RoadStop from)
    {
        var seen = new HashSet<RoadStop> { from };
        var pending = new Queue<RoadStop>([from]);
        while (pending.TryDequeue(out var node))
        {
            if (node.Kind != RoadStopKind.NewNode)
            {
                return true;
            }

            foreach (var piece in _piecesAt[node].Where(piece => !IsReused(piece) && StaysBesideARoad(piece)))
            {
                foreach (var next in new[] { Normal(StartOf(piece)), Normal(EndOf(piece)) }.Where(seen.Add))
                {
                    pending.Enqueue(next);
                }
            }
        }

        return false;
    }

    private bool StaysBesideARoad(PlanPiece piece) =>
        _graph.NearPiece(piece.Section, AxisOf(piece)).Exists(near => StaysBeside(near, piece));

    private bool IsReused(PlanPiece piece) => _roads[piece.Section][piece.Stop] is not null;

    private void AddToItsNodes(PlanPiece piece)
    {
        if (AxisOf(piece).Length < 2)
        {
            return;
        }

        _pieces.Add(piece);
        foreach (var node in new[] { Normal(StartOf(piece)), Normal(EndOf(piece)) })
        {
            if (!_piecesAt.TryGetValue(node, out var pieces))
            {
                _piecesAt[node] = pieces = [];
            }

            pieces.Add(piece);
        }
    }

    private bool StaysBeside(NearSection near, PlanPiece piece) =>
        !FootbridgePlan.AreOnTwoLevels(_rules, _graph.Plan.Sections[piece.Section].TypeId, near.Section.TypeId)
        && Probes(AxisOf(piece)).All(point =>
            RoadPlanTopology.ClosestOn(near.Axis, point).SquaredDistanceMm2 < _spacingSquared);

    // The pieces of a run are all that road or none is: a run half taken for the road would leave the rest loose.
    private bool IsOfABranch(NearSection near, PlanPiece piece)
    {
        if (!_branches.TryGetValue((piece, near.Section.Id), out var isABranch))
        {
            var run = RunBeside(near, piece);
            isABranch = IsABranch(near, run);
            foreach (var member in run)
            {
                _branches[(member.Piece, near.Section.Id)] = isABranch;
            }
        }

        return isABranch;
    }

    // The pieces that go on from this one, both ways, through nodes of the plan where no other piece ends, while they
    // stay beside the road; each turned the way the run is walked.
    private List<WalkedPiece> RunBeside(NearSection near, PlanPiece piece)
    {
        var origin = new WalkedPiece(piece, IsReversed: false);
        var before = GoingOn(near, origin with { IsReversed = true }).Select(member => member with { IsReversed = !member.IsReversed });

        return [.. before.Reverse(), origin, .. GoingOn(near, origin)];
    }

    private IEnumerable<WalkedPiece> GoingOn(NearSection near, WalkedPiece from)
    {
        for (var next = NextOf(from); next is { } piece && piece.Piece != from.Piece && StaysBeside(near, piece.Piece); next = NextOf(piece))
        {
            yield return piece;
        }
    }

    private WalkedPiece? NextOf(WalkedPiece walked)
    {
        var node = Normal(LastOf(walked));
        if (node.Kind != RoadStopKind.NewNode || _piecesAt[node] is not { Count: 2 } pieces)
        {
            return null;
        }

        var next = pieces[0] == walked.Piece ? pieces[1] : pieces[0];

        return new(next, IsReversed: Normal(StartOf(next)) != node);
    }

    // [PREGUNTA: aplicada la recomendada] A run that leaves a junction with that road by an angle a junction allows, and
    // no chord of which goes along it, is not that road, however close to it its other end stays (story 079b-5; the
    // rule of CA-H075-0). With both ends on the road, or none, it is.
    private bool IsABranch(NearSection near, List<WalkedPiece> run)
    {
        var startsOnIt = RoadPlanChecks.Shares(FirstOf(run[0]), near.Section);
        if (startsOnIt == RoadPlanChecks.Shares(LastOf(run[^1]), near.Section))
        {
            return false;
        }

        var leaving = startsOnIt ? run[0] : run[^1] with { IsReversed = !run[^1].IsReversed };

        return LeavesByAnAllowedAngle(near, leaving) && !run.Any(member => HasAChordAlong(near, member.Piece));
    }

    private bool LeavesByAnAllowedAngle(NearSection near, WalkedPiece piece)
    {
        var axis = AxisOf(piece.Piece).ToArray();
        if (piece.IsReversed)
        {
            Array.Reverse(axis);
        }

        var node = FirstOf(piece);
        var planned = _graph.Plan.Sections[piece.Piece.Section];
        var leaving = AxisBranch.Of(0, axis, planned.WidthMm, AxisBranch.StopsOf(planned.Stroke));
        var stopsOfTheRoad = AxisBranch.StopsOf(near.Section.Stroke);

        return WaysAlong(near, node)
            .Select(way => AxisBranch.Of(1, way, near.Section.WidthMm, stopsOfTheRoad))
            .All(way => _rules.JunctionLimits.CheckAngles(node.Position, [leaving, way]) is null);
    }

    // What goes beside the road and is moved onto a node of it leaves that node by an angle nobody drew: the chords
    // drawn count too.
    private bool HasAChordAlong(NearSection near, PlanPiece piece) =>
        HasAChordAlong(near, piece, AxisOf(piece).ToArray())
        || ((StartOf(piece).IsJoinedNearby || EndOf(piece).IsJoinedNearby) && HasAChordAlong(near, piece, DrawnAxisOf(piece)));

    private bool HasAChordAlong(NearSection near, PlanPiece piece, Mm2[] axis) => axis.Zip(axis.Skip(1))
        .Any(chord => GoesAlong(near, chord.First, chord.Second, _graph.Plan.Sections[piece.Section].WidthMm));

    // The stroke between the points of it closest to the two nodes of the piece.
    private Mm2[] DrawnAxisOf(PlanPiece piece)
    {
        var axis = RoadPlanTopology.SampleAxis(_graph.Plan.Sections[piece.Section].Stroke);
        var from = RoadPlanTopology.ClosestOn(axis, StartOf(piece).Position);
        var to = RoadPlanTopology.ClosestOn(axis, EndOf(piece).Position);

        return AxisWalk.Between(axis, from.Position, from.LengthAlongMm, to.Position, to.LengthAlongMm);
    }

    // Whether a chord makes less than the least angle of a junction with the road beside its middle, either way.
    private bool GoesAlong(NearSection near, Mm2 from, Mm2 to, int widthMm)
    {
        var middle = Middle(from, to);
        var beside = Enumerable.Range(0, near.Axis.Length - 1)
            .MinBy(i => RoadPlanTopology.ClosestOn(near.Axis.Slice(i, 2), middle).SquaredDistanceMm2);
        var (first, second) = (near.Axis.Span[beside], near.Axis.Span[beside + 1]);
        var (x, z) = (second.X - first.X, second.Z - first.Z);
        var leaving = new JunctionBranch(0, to, widthMm);

        return new Mm2[] { new(from.X + x, from.Z + z), new(from.X - x, from.Z - z) }
            .Select(way => new JunctionBranch(1, way, near.Section.WidthMm))
            .Any(way => _rules.JunctionLimits.CheckAngles(from, [leaving, way]) is not null);
    }

    private ReadOnlyMemory<Mm2> AxisOf(PlanPiece piece) => _graph.Piece(piece.Section, piece.Stop);

    private RoadStop StartOf(PlanPiece piece) => _graph.Topology[piece.Section].Stops[piece.Stop];

    private RoadStop EndOf(PlanPiece piece) => _graph.Topology[piece.Section].Stops[piece.Stop + 1];

    private RoadStop FirstOf(WalkedPiece walked) => walked.IsReversed ? EndOf(walked.Piece) : StartOf(walked.Piece);

    private RoadStop LastOf(WalkedPiece walked) => walked.IsReversed ? StartOf(walked.Piece) : EndOf(walked.Piece);

    private static RoadStop Normal(RoadStop stop) => RoadPlanJunctions.Normal(stop);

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
            probes.Add(Middle(from, to));
            probes.Add(to);
        }

        return probes;
    }

    private static Mm2 Middle(Mm2 from, Mm2 to) =>
        new((int)(((long)from.X + to.X) / 2), (int)(((long)from.Z + to.Z) / 2));

    /// <summary>A piece of a plan section, from one of its stops to the next.</summary>
    private readonly record struct PlanPiece(int Section, int Stop);

    /// <summary>A piece as a run walks it: from its start to its end, or reversed.</summary>
    private readonly record struct WalkedPiece(PlanPiece Piece, bool IsReversed);
}
