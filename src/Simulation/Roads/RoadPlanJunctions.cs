using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Where things are along an axis. Its vertices are placed by walking it, by their index, never by the closest
/// point of the axis to them: a stroke that comes back onto itself passes twice by the same place, and would lose
/// the vertices of its way back to where it first passed. Pure.
/// </summary>
internal static class AxisWalk
{
    /// <summary>The length along of a point given by its position alone: where the axis first passes closest.</summary>
    public static long AlongOf(ReadOnlyMemory<Mm2> axis, Mm2 point) => RoadPlanTopology.ClosestOn(axis, point).LengthAlongMm;

    /// <summary>
    /// The vertices of an axis strictly between two lengths along it, never its first or last one, with the two
    /// points at the ends. Lengths are summed and rounded as <see cref="AxisQueries"/> does, so a vertex where the
    /// axis passes only once is where <see cref="AlongOf"/> puts it.
    /// </summary>
    public static Mm2[] Between(ReadOnlySpan<Mm2> axis, Mm2 from, long fromMm, Mm2 to, long toMm)
    {
        var lengths = LengthsOf(axis);
        var inner = new List<Mm2>();
        for (var i = 1; i < axis.Length - 1; i++)
        {
            if (lengths[i] > fromMm && lengths[i] < toMm)
            {
                inner.Add(axis[i]);
            }
        }

        return [from, .. inner, to];
    }

    /// <summary>The length of the whole axis, walked: its end may lie where it passed before.</summary>
    public static long LengthOf(ReadOnlySpan<Mm2> axis) => LengthsOf(axis)[^1];

    // The length along of each vertex, by its index.
    private static long[] LengthsOf(ReadOnlySpan<Mm2> axis)
    {
        var lengths = new long[axis.Length];
        double travelled = 0;
        for (var i = 1; i < axis.Length; i++)
        {
            travelled += DetMath.Sqrt(Predicates.Dot(axis[i - 1], axis[i], axis[i]));
            lengths[i] = GeoRound.ToInt32(travelled);
        }

        return lengths;
    }
}

/// <summary>A piece of a plan section between two of its nodes, which are normalised stops.</summary>
/// <param name="Stroke">The stroke of its section, whose points say where its lines and arcs meet.</param>
/// <param name="TypeId">The road type of its section.</param>
/// <param name="IsOfTheNetwork">Whether its section is a road of the network laid again where it was.</param>
internal readonly record struct PlanEdge(
    int Section, RoadStop From, RoadStop To, ReadOnlyMemory<Mm2> Axis, int WidthMm, Stroke Stroke, int TypeId,
    bool IsOfTheNetwork = false);

/// <summary>What the platforms of the junctions of a plan are checked with.</summary>
/// <param name="Sections">The sections of the plan.</param>
internal sealed record PlatformCheck(RoadPlanElevation Elevation, IReadOnlyList<RoadPlanSection> Sections);

/// <summary>A road that ends on two nodes of the junctions of a plan, of the plan or of the network.</summary>
/// <param name="Section">The plan section it is a piece of, or -1 for a road of the network.</param>
/// <param name="ExistingId">The existing section it is or is a part of, or zero.</param>
internal readonly record struct JunctionEdge(
    long SegmentId, RoadStop From, RoadStop To, ReadOnlyMemory<Mm2> Axis, int WidthMm, int Section, long ExistingId);

/// <summary>Where the strip of one branch of a node of a curve ends: its right and its left, seen from the node.</summary>
internal readonly record struct CurveCut(Mm2 Right, Mm2 Left);

/// <summary>How a road leaves one of its ends.</summary>
/// <param name="Branch">Along the line or arc that ends there.</param>
/// <param name="Before">The line or arc before that one, walked towards the end; null if there is none.</param>
internal readonly record struct RoadEnd(JunctionBranch Branch, JointWay? Before);

/// <summary>
/// When a road goes on smoothly from another at a node: a node of a curve (story 078), in the network and among the ends
/// of a plan alike (CA-H079-7b).
/// </summary>
internal static class SmoothJoin
{
    /// <summary>
    /// The branch along the line or arc of a stroke at one of its ends. The half of a short arc that StrokeNodes cuts is
    /// sampled as one chord, a line to <see cref="AxisBranch"/>, which leaves the node by half the turn of that half.
    /// </summary>
    public static RoadEnd Along(JunctionBranch branch, Stroke stroke, bool fromItsEnd)
    {
        var hasOneBefore = stroke.Primitives.Length > 1;

        // Walked the other way round, an arc bulges to the other side.
        return fromItsEnd
            ? new(
                branch with { End = stroke.Points[^2].Position, SagittaMm = -stroke.Primitives[^1].SagittaMm },
                hasOneBefore ? JointWay.Of(stroke, stroke.Primitives.Length - 2, toItsEnd: true) : null)
            : new(
                branch with { End = stroke.Points[1].Position, SagittaMm = stroke.Primitives[0].SagittaMm },
                hasOneBefore ? JointWay.Of(stroke, 1, toItsEnd: false) : null);
    }

    /// <summary>
    /// The ways two branches leave the node by if they go on smoothly from each other, or null: if their tangents turn no
    /// more than a gentle turn of StraightStroke (CA-H077-2b), or than the grid turns them. It turns a line of a few
    /// millimetres, or the arc of a slight turn, more than a gentle turn: then the longer of the two says the way of both, and
    /// a line that short hides no corner with what comes before it (story 068d).
    /// Decided in integers on the tangents (TD-478), with the minimum radius of the type of each branch; where they
    /// differ, the larger one, the strictest bound (CA-H036-1).
    /// </summary>
    public static (Mm2 First, Mm2 Second)? HeadingsAt(
        Mm2 node, (RoadEnd First, RoadEnd Second) ends, IRoadRulesReader rules, params int[] types)
    {
        var curve = rules.StrokeLimitsOf(types.MaxBy(type => rules.Types[type].MinCurveRadiusMm)).Curve;
        var (first, second) = (new BranchAxis(node, ends.First.Branch).Heading, new BranchAxis(node, ends.Second.Branch).Heading);
        if (StraightStroke.IsGentleTurn(new(first, node, second), curve))
        {
            return (first, second);
        }

        var (one, other) = (WayTo(node, ends.First.Branch), WayTo(node, ends.Second.Branch));
        if (!StraightStroke.GoOn(one, other, curve)
            || (ends.First.Before is { } beforeOne && StraightStroke.HidesACorner(beforeOne, one, other, curve))
            || (ends.Second.Before is { } beforeOther && StraightStroke.HidesACorner(beforeOther, other, one, curve)))
        {
            return null;
        }

        return one.Arriving().LengthSquared > other.Arriving().LengthSquared
            ? (first, Across(node, first))
            : (Across(node, second), second);
    }

    // Walked towards the node, an arc bulges to the other side.
    private static JointWay WayTo(Mm2 node, JunctionBranch branch) => new(branch.End, node, -branch.SagittaMm);

    private static Mm2 Across(Mm2 node, Mm2 heading) => new((2 * node.X) - heading.X, (2 * node.Z) - heading.Z);
}

/// <summary>
/// The junctions a plan makes or changes (roads rule 1; ADR-0016 D4): its nodes, the existing nodes at the other
/// end of the roads it splits or joins, and every road at them, fused by <see cref="CompoundJunction.Merge"/>.
/// The evaluator and the pieces of the plan take them from here (ADR-0016 D8). Pure.
/// </summary>
internal sealed class PlanJunctionSet
{
    // Technical value: room for the parts of one split section, far above the nodes a plan can add on it.
    private const int PartBits = 16;

    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly List<JunctionEdge> _edges = [];
    private readonly List<RoadStop> _nodes;

    // Only looked up, never walked.
    private readonly Dictionary<RoadStop, long> _newIds;
    private readonly Dictionary<long, RoadStop> _byId = [];
    private readonly Dictionary<int, (Stroke Stroke, int TypeId, bool IsOfTheNetwork)> _planSections = [];
    private readonly Dictionary<(RoadStop Node, long SegmentId), CurveCut> _curveCuts = [];
    private readonly HashSet<RoadStop> _curveNodes = [];

    // The branches of each node of the set, looked at once: every road at a node comes in with it.
    private readonly Dictionary<RoadStop, JunctionBranch[]> _branches = [];
    private CompoundJunction[] _fused = [];

    public PlanJunctionSet(
        IRoadNetworkReader roads, IRoadRulesReader rules, IReadOnlyList<RoadStop> planStops, IReadOnlyList<PlanEdge> plan)
    {
        _roads = roads;
        _rules = rules;
        foreach (var edge in plan)
        {
            _planSections[edge.Section] = (edge.Stroke, edge.TypeId, edge.IsOfTheNetwork);
        }

        _edges.AddRange(plan.Select((edge, i) => new JunctionEdge(
            CompoundJunction.ProvisionalId(i), edge.From, edge.To, edge.Axis, edge.WidthMm, edge.Section, 0)));
        _nodes = planStops.Select(RoadPlanJunctions.Normal).Distinct().ToList();
        PlanNodeCount = _nodes.Count;
        var sections = new SortedDictionary<long, NearSection>();
        var neighbours = AddExistingRoads(BuiltStops(planStops, plan), sections);
        _newIds = _nodes.Where(node => node.Kind != RoadStopKind.ExistingNode)
            .Select((node, i) => (node, CompoundJunction.ProvisionalId(i)))
            .ToDictionary(pair => pair.node, pair => pair.Item2);

        // A fusion runs on through the neighbours it takes in (U2): their own neighbours come in too, until no
        // junction of the plan reaches a node whose roads are not all in.
        do
        {
            AddNeighbours(neighbours, sections);
            FindCurveNodes(sections);
            (Junctions, var chains) = MergeNodes();
            Curves = new(this, chains, Junctions);
            neighbours = [.. FusedNeighbours(), .. chains.Missing];
        }
        while (neighbours.Count > 0);
    }

    public IRoadNetworkReader Roads => _roads;

    public IRoadRulesReader Rules => _rules;

    /// <summary>The roads of the plan, in its order, and then those of the network at its junctions.</summary>
    public IReadOnlyList<JunctionEdge> Edges => _edges;

    /// <summary>The nodes of the plan, and then the neighbours a junction of it may fuse with.</summary>
    public IReadOnlyList<RoadStop> Nodes => _nodes;

    /// <summary>How many of <see cref="Nodes"/>, from the first, are nodes of the plan.</summary>
    public int PlanNodeCount { get; }

    /// <summary>By identifier.</summary>
    public CompoundJunction[] Junctions { get; private set; } = [];

    /// <summary>How the branches of the junctions go on through the nodes of curves.</summary>
    public CurveBranches Curves { get; }

    /// <summary>The node of a junction by its identifier.</summary>
    public RoadStop NodeOf(long id) => _byId[id];

    /// <summary>
    /// Where the strip of that segment ends at a node of a curve, or null at any other node. A node of a curve has
    /// two tangent branches of one width (ADR-0016, note of 2026-12-21): no junction, no platform, and one cut that
    /// both strips share (story 078).
    /// </summary>
    public CurveCut? CurveCutOf(RoadStop node, long segmentId) =>
        _curveCuts.TryGetValue((node, segmentId), out var cut) ? cut : null;

    /// <summary>Whether the node is a node of a curve, which joins two strips with one cut.</summary>
    public bool IsCurveNode(RoadStop node) => _curveNodes.Contains(node);

    /// <summary>Whether the node is in the set, with every road at it.</summary>
    public bool Knows(RoadStop node) => _branches.ContainsKey(node);

    /// <summary>The branches of a node of the set, each up to where its first line or arc ends.</summary>
    public JunctionBranch[] BranchesAt(RoadStop node) => _branches[node];

    /// <summary>The nodes whose roads the platform of a junction reaches: its own, and those of curves it goes past.</summary>
    public IEnumerable<RoadStop> NodesUnder(CompoundJunction junction) => junction.NodeIds.ToArray().Select(NodeOf)
        .Concat(Curves.PastItsNodes(junction).SelectMany(edge => new[] { edge.From, edge.To }).Where(IsCurveNode))
        .Distinct();

    /// <summary>The nodes under a platform with any of these, as the network is.</summary>
    public static IReadOnlySet<RoadNodeId> JunctionsAt(
        IRoadNetworkReader roads, IRoadRulesReader rules, IEnumerable<RoadNodeId> nodes)
    {
        // Only looked up, never walked.
        var stops = nodes.Select(node => new RoadStop(RoadStopKind.ExistingNode, default, node.Value, null, false)).ToHashSet();
        var set = new PlanJunctionSet(roads, rules, [.. stops], []);

        return set.Junctions.Where(junction => junction.BranchCount >= CompoundJunction.FewestBranchesOfAJunction)
            .Select(set.NodesUnder)
            .Where(under => under.Any(stops.Contains))
            .SelectMany(under => under.Select(stop => new RoadNodeId(stop.EntityId)))
            .ToHashSet();
    }

    /// <summary>The other road at a node of a curve.</summary>
    public JunctionEdge OtherRoadAt(RoadStop curveNode, long segmentId) =>
        EdgeOf(_branches[curveNode].First(branch => branch.SegmentId != segmentId).SegmentId);

    /// <summary>
    /// Why a junction cannot be built, with the roads that leave its nodes: a branch that goes on may be named after
    /// another road of its chain.
    /// </summary>
    public JunctionCause? CauseOf(CompoundJunction junction) => junction.Cause is { Reason: JunctionLimits.AngleReason }
        ? _fused.First(fused => fused.Id == junction.Id).Cause
        : junction.Cause;

    public long IdOf(RoadStop node) => node.Kind == RoadStopKind.ExistingNode ? node.EntityId : _newIds[node];

    // A normalised existing node keeps only its id.
    public Mm2 PositionOf(RoadStop stop) =>
        stop.Kind == RoadStopKind.ExistingNode ? _roads.Node(new RoadNodeId(stop.EntityId)).Position : stop.Position;

    /// <summary>
    /// The stops the build makes a node at. A new stop that only pieces reusing a road reach is none of them: the build
    /// makes its nodes at the ends of the pieces it lays (BuildRoadHandler).
    /// </summary>
    public static List<RoadStop> BuiltStops(IReadOnlyList<RoadStop> planStops, IReadOnlyList<PlanEdge> plan)
    {
        // Only looked up, never walked.
        var ends = plan.SelectMany(edge => new[] { edge.From, edge.To }).ToHashSet();

        return [.. planStops.Where(stop => stop.Kind == RoadStopKind.ExistingNode || ends.Contains(RoadPlanJunctions.Normal(stop)))];
    }

    // The roads of the network at the nodes of the plan, split where the plan adds a node on them. Returns the
    // nodes at their other end, which a new junction may fuse with.
    private List<RoadStop> AddExistingRoads(IReadOnlyList<RoadStop> planStops, SortedDictionary<long, NearSection> sections)
    {
        var split = new SortedSet<long>(_nodes.Where(node => node.Kind == RoadStopKind.OnSection).Select(node => node.EntityId));
        var joined = _nodes.Where(node => node.Kind == RoadStopKind.ExistingNode).ToList();
        foreach (var near in joined.SelectMany(SectionsAt).Concat(split.Select(Near)))
        {
            sections[near.Section.Id.Value] = near;
        }

        var neighbours = new List<RoadStop>();
        foreach (var near in sections.Values)
        {
            var along = RoadPlanJunctions.NodesAlong(near, planStops);
            AddSplitRoad(near, along);
            neighbours.AddRange(new[] { along[0], along[^1] }.Where(stop => !_nodes.Contains(stop)));
        }

        return neighbours;
    }

    // The neighbours as nodes, with every road at them that is not in yet, whole.
    private void AddNeighbours(List<RoadStop> neighbours, SortedDictionary<long, NearSection> sections)
    {
        foreach (var neighbour in neighbours.Distinct().Where(neighbour => !_nodes.Contains(neighbour)).ToList())
        {
            _nodes.Add(neighbour);
            foreach (var near in SectionsAt(neighbour).Where(near => !sections.ContainsKey(near.Section.Id.Value)))
            {
                sections[near.Section.Id.Value] = near;
                AddSplitRoad(near, [ExistingStop(near.Section.Start), ExistingStop(near.Section.End)]);
            }
        }
    }

    private (CompoundJunction[] Junctions, BranchChains Chains) MergeNodes()
    {
        _byId.Clear();
        foreach (var node in _nodes)
        {
            _byId[IdOf(node)] = node;
        }

        var nodes = _nodes.Where(node => _branches[node].Length > 0 && !IsCurveNode(node)).ToList();
        _fused = Merge(nodes, BranchesAt);
        var chains = new BranchChains(this, _fused);
        var continued = nodes.ToDictionary(node => node, chains.At);

        return (chains.GoOn ? Merge(nodes, node => continued[node]) : _fused, chains);
    }

    private CompoundJunction[] Merge(List<RoadStop> nodes, Func<RoadStop, JunctionBranch[]> branchesOf) => CompoundJunction.Merge(
        [.. nodes.Select(node => new JunctionNode(IdOf(node), PositionOf(node), branchesOf(node)))],
        _rules.JunctionShape,
        _rules.JunctionLimits);

    // The nodes of curves among those of the set that have not been looked at yet. The roads that leave one lead to the
    // junctions whose platforms may reach past it, so their other ends come in too, until none of them is one.
    private void FindCurveNodes(SortedDictionary<long, NearSection> sections)
    {
        List<RoadStop> beyond;
        do
        {
            foreach (var node in _nodes.Where(node => !_branches.ContainsKey(node)))
            {
                var branches = FindBranchesAt(node);
                _branches[node] = branches;
                if (AddCurveCuts(node, branches))
                {
                    _curveNodes.Add(node);
                }
            }

            beyond = [.. _edges.Where(edge => IsCurveNode(edge.From) || IsCurveNode(edge.To))
                .SelectMany(edge => new[] { edge.From, edge.To })
                .Where(stop => !Knows(stop))
                .Distinct()];
            AddNeighbours(beyond, sections);
        }
        while (beyond.Count > 0);
    }

    // A node of two branches of one width that go on smoothly from each other is a node of a curve: it gets the cut its
    // strips share instead of a junction.
    private bool AddCurveCuts(RoadStop node, JunctionBranch[] branches)
    {
        if (branches.Length != 2 || branches[0].WidthMm != branches[1].WidthMm)
        {
            return false;
        }

        var position = PositionOf(node);
        var types = branches.Select(branch => TypeOf(EdgeOf(branch.SegmentId))).ToArray();
        var tangent = (TangentBranch(branches[0], position), TangentBranch(branches[1], position));
        if (SmoothJoin.HeadingsAt(position, tangent, _rules, types) is not { } headings)
        {
            return false;
        }

        var cut = Mitre(position, headings.First, headings.Second, branches[0].WidthMm);
        _curveCuts[(node, branches[0].SegmentId)] = cut;
        _curveCuts[(node, branches[1].SegmentId)] = new(cut.Left, cut.Right);

        return true;
    }

    // The branch along the line or arc of its stroke that ends at the node, or as it is when the stroke does not end there.
    private RoadEnd TangentBranch(JunctionBranch branch, Mm2 position)
    {
        var stroke = StrokeOf(EdgeOf(branch.SegmentId));
        var startsHere = stroke.Points[0].Position == position;

        return startsHere || stroke.Points[^1].Position == position
            ? SmoothJoin.Along(branch, stroke, fromItsEnd: !startsHere)
            : new(branch, null);
    }

    // Half a width to each side across the mean of the two ways, as a vertex inside a strip (StripRings.Beside),
    // seen from the first branch; the second sees it the other way round.
    private static CurveCut Mitre(Mm2 node, Mm2 firstHeading, Mm2 secondHeading, int widthMm)
    {
        var (first, second) = (Unit(node, firstHeading), Unit(node, secondHeading));
        var (x, z) = Unit(first.X - second.X, first.Z - second.Z);
        var half = widthMm / 2.0;

        // South is +Z, so the left of a way (x, z) is (z, -x).
        return new(
            new(GeoRound.ToInt32(node.X - (z * half)), GeoRound.ToInt32(node.Z + (x * half))),
            new(GeoRound.ToInt32(node.X + (z * half)), GeoRound.ToInt32(node.Z - (x * half))));
    }

    private static (double X, double Z) Unit(Mm2 from, Mm2 to) => Unit((double)to.X - from.X, (double)to.Z - from.Z);

    private static (double X, double Z) Unit(double x, double z)
    {
        var length = DetMath.Sqrt((x * x) + (z * z));

        return (x / length, z / length);
    }

    // The ends of the roads that are not nodes yet, of the junctions that fuse a node of the plan with others.
    private List<RoadStop> FusedNeighbours()
    {
        // Only looked up, never walked.
        var planNodes = _nodes.Take(PlanNodeCount).ToHashSet();
        var known = _nodes.ToHashSet();

        return [.. Junctions
            .Where(junction => junction.NodeIds.Length > 1 && junction.NodeIds.ToArray().Any(id => planNodes.Contains(_byId[id])))
            .SelectMany(junction => junction.NodeIds.ToArray())
            .SelectMany(id => _edges.Where(edge => edge.From == _byId[id] || edge.To == _byId[id]))
            .SelectMany(edge => new[] { edge.From, edge.To })
            .Where(stop => !known.Contains(stop))
            .Distinct()];
    }

    private void AddSplitRoad(NearSection near, List<RoadStop> along)
    {
        var whole = along.Count == 2;

        // The ends of the section are those of its axis, even where it passes by them again.
        var lengths = along.Select((stop, i) => i == 0 ? 0L : i == along.Count - 1 ? long.MaxValue
            : AxisWalk.AlongOf(near.Axis, PositionOf(stop))).ToArray();
        for (var i = 0; i + 1 < along.Count; i++)
        {
            var id = whole ? near.Section.Id.Value : PartId(near.Section.Id.Value, i);
            var axis = AxisWalk.Between(
                near.Axis.Span, PositionOf(along[i]), lengths[i], PositionOf(along[i + 1]), lengths[i + 1]);
            _edges.Add(new(id, along[i], along[i + 1], axis, near.Section.WidthMm, -1, near.Section.Id.Value));
        }
    }

    private static RoadStop ExistingStop(RoadNodeId id) => new(RoadStopKind.ExistingNode, default, id.Value, null, false);

    // The provisional identifier of a part of a split existing section, by the section and the part along it, past
    // every one the plan's own pieces take: adding to the plan does not renumber it (ADR-0016 D4).
    private static long PartId(long sectionId, int part) =>
        checked(CompoundJunction.ProvisionalId(int.MaxValue) + 1 + (sectionId << PartBits) + part);

    private JunctionBranch[] FindBranchesAt(RoadStop node)
    {
        var position = PositionOf(node);
        var branches = new List<JunctionBranch>();
        foreach (var edge in _edges.Where(edge => edge.From != edge.To && (edge.From == node || edge.To == node)))
        {
            var axis = edge.Axis.ToArray();
            if (edge.From != node)
            {
                Array.Reverse(axis);
            }

            if (axis[1] != position)
            {
                // An arc leaves the node along its tangent, however short its first chord (TD-478, story 070).
                branches.Add(AxisBranch.Of(edge.SegmentId, axis, edge.WidthMm, AxisBranch.StopsOf(StrokeOf(edge))));
            }
        }

        return [.. branches];
    }

    /// <summary>
    /// The lines and arcs of a road from one of its ends: all of them up to the other end, or to the first bend of its
    /// stroke, for a road a branch goes on along; only the first one for a road that leaves a junction.
    /// </summary>
    public JunctionStretch[] StretchesOf(JunctionEdge edge, RoadStop from)
    {
        if (!IsCurveNode(from))
        {
            var branch = _branches[from].First(branch => branch.SegmentId == edge.SegmentId);

            return [new(branch.End, branch.SagittaMm)];
        }

        var axis = edge.Axis.ToArray();
        if (edge.From != from)
        {
            Array.Reverse(axis);
        }

        var stops = AxisBranch.StopsOf(StrokeOf(edge));
        var stretches = new List<JunctionStretch>();
        var at = 0;
        do
        {
            var branch = AxisBranch.Of(edge.SegmentId, axis.AsSpan(at), edge.WidthMm, stops);
            stretches.Add(new(branch.End, branch.SagittaMm));
            at = Array.IndexOf(axis, branch.End, at + 1);
        }
        while (at < axis.Length - 1 && !(stops.Contains(axis[at]) && PiecePartition.Turns(axis[at - 1], axis[at], axis[at + 1])));

        return [.. stretches];
    }

    /// <summary>Whether the edge is a whole road that was there before the plan, and not one it adds or splits.</summary>
    public bool WasThere(JunctionEdge edge) => edge.Section >= 0
        ? _planSections[edge.Section].IsOfTheNetwork
        : edge.SegmentId == edge.ExistingId;

    public JunctionEdge EdgeOf(long segmentId) => _edges.First(edge => edge.SegmentId == segmentId);

    private Stroke StrokeOf(JunctionEdge edge) =>
        edge.Section >= 0 ? _planSections[edge.Section].Stroke : _roads.Section(new(edge.ExistingId)).Stroke;

    private int TypeOf(JunctionEdge edge) =>
        edge.Section >= 0 ? _planSections[edge.Section].TypeId : _roads.Section(new(edge.ExistingId)).TypeId;

    // Of a node of the network, whose branches are the same for the plan and for whoever changes it later.
    private IEnumerable<NearSection> SectionsAt(RoadStop node) => RoadTerraformingRequest
        .BranchesAt(_roads, new(node.EntityId))
        .Select(road => new NearSection(road, _roads.Axis(road.Id)));

    private NearSection Near(long sectionId)
    {
        var id = new RoadSectionId(sectionId);

        return new(_roads.Section(id), _roads.Axis(id));
    }
}

/// <summary>The platform of a junction and the nodes whose roads it reaches: several, when they are close to each other.
/// </summary>
internal sealed record PlatformOverNodes(JunctionPlatform Platform, ImmutableArray<RoadStop> Nodes);

/// <summary>
/// The limits the junctions of a plan break and the platforms they lay (roads rule 1; ADR-0016 D4), over the
/// junctions of <see cref="PlanJunctionSet"/>. Pure.
/// </summary>
internal sealed class RoadPlanJunctions
{
    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly PlanJunctionSet _set;
    private readonly Dictionary<int, List<ClassedReason>> _reasons = [];
    private readonly Dictionary<int, List<PlatformOverNodes>> _platforms = [];
    private readonly RoadPlanRamps _ramps;

    public RoadPlanJunctions(
        PlanJunctionSet set, IReadOnlyList<RoadStop> planStops, IReadOnlyList<PlanEdge> plan, PlatformCheck platforms)
    {
        _roads = set.Roads;
        _rules = set.Rules;
        _set = set;
        _ramps = new(plan);
        FindCauses(planStops, platforms);
    }

    /// <summary>The limits broken by the junctions this section of the plan is a branch of.</summary>
    public IEnumerable<ClassedReason> ReasonsOf(int section) => _reasons.GetValueOrDefault(section) ?? [];

    /// <summary>The platforms of the junctions this section of the plan is a branch of.</summary>
    public ImmutableArray<JunctionPlatform> PlatformsOf(int section) =>
        [.. PlatformsOverNodesOf(section).Select(over => over.Platform)];

    /// <summary>The same, each with the nodes whose roads it reaches.</summary>
    public IReadOnlyList<PlatformOverNodes> PlatformsOverNodesOf(int section) => _platforms.GetValueOrDefault(section) ?? [];

    /// <summary>The pieces of this section of the plan that leave a platform.</summary>
    public IReadOnlyList<RampedPiece> RampsOf(int section) => _ramps.Of(section);

    /// <summary>The nodes along an existing section once the plan adds its own on it, from its start to its end.</summary>
    public static List<RoadStop> NodesAlong(NearSection near, IEnumerable<RoadStop> planStops)
    {
        var added = planStops.Where(stop => stop.Kind == RoadStopKind.OnSection && stop.EntityId == near.Section.Id.Value)
            .Select(Normal)
            .Distinct()
            .OrderBy(stop => AxisWalk.AlongOf(near.Axis, stop.Position))
            .ThenBy(stop => stop.Position.X)
            .ThenBy(stop => stop.Position.Z);

        return [ExistingStop(near.Section.Start), .. added, ExistingStop(near.Section.End)];
    }

    // Only what makes the node the same one counts.
    public static RoadStop Normal(RoadStop stop) =>
        new(stop.Identity.Kind, stop.Identity.Position, stop.Identity.EntityId, null, false);

    private static RoadStop ExistingStop(RoadNodeId id) => new(RoadStopKind.ExistingNode, default, id.Value, null, false);

    private void FindCauses(IReadOnlyList<RoadStop> planStops, PlatformCheck platforms)
    {
        foreach (var junction in _set.Junctions)
        {
            var stops = junction.NodeIds.ToArray().Select(_set.NodeOf).ToList();
            var sections = SectionsOf([.. stops]).ToList();
            if (_set.CauseOf(junction) is { } cause)
            {
                // A neighbour of the plan has no branch of it: its reason goes to what split the road between, or to what
                // changed the nodes its branches reach.
                AddReason(
                    sections.Count > 0
                        ? sections
                        : SectionsSplittingRoadsAt([.. stops]).Union(SectionsOf([.. _set.Curves.NodesReachedBy(junction)])),
                    ReasonOf(cause));
            }

            LayPlatform(junction, stops, planStops, sections, platforms);
        }
    }

    // A node of the network prevails over the ones the plan adds (rule 3). The platform is no steeper than the
    // gentlest road that reaches it, built or planned.
    private void LayPlatform(
        CompoundJunction junction, List<RoadStop> stops, IReadOnlyList<RoadStop> planStops, List<int> sections,
        PlatformCheck platforms)
    {
        if (sections.Count == 0)
        {
            return;
        }

        var node = stops.OrderBy(stop => stop.Kind == RoadStopKind.ExistingNode ? 0 : 1).First();
        var site = node.Kind == RoadStopKind.ExistingNode
            ? node with { Position = _set.PositionOf(node), HeightTenthMm = _roads.Node(new(node.EntityId)).HeightTenthMm }
            : planStops.Where(stop => Normal(stop) == node).OrderBy(stop => stop.HeightTenthMm is null).First();
        var past = _set.Curves.PastItsNodes(junction);
        var reaching = _set.Edges.Where(edge => stops.Contains(edge.From) || stops.Contains(edge.To)).Concat(past).ToList();
        var maxRise = reaching.Min(edge => _rules.Elevation.MaxRisePpmByType[TypeOf(edge, platforms)]);
        if (platforms.Elevation.PlatformOf(junction, site, maxRise) is not { } platform)
        {
            return;
        }

        sections = [.. sections.Concat(past.Where(edge => edge.Section >= 0).Select(edge => edge.Section)).Distinct()];
        Publish(sections, new(platform.Published, [.. _set.NodesUnder(junction)]));
        _ramps.Add([.. platform.Cuts.SelectMany(_set.Curves.PerRoad)], platform.Published.Plane);

        // [PREGUNTA: aplicada la recomendada] Only a road that follows the terrain binds its platform to the
        // adjustment of rule 3: among fixed grades the earthworks cut and fill it.
        if (reaching.All(edge => ProfileOf(edge, platforms) == RoadProfileMode.FixedGrade))
        {
            return;
        }

        if (platform.IsApart)
        {
            AddReason(sections, ClassedReason.NotBuildable(RoadPlanReasons.TerrainAdjustment, 0, 0));
        }
    }

    private void Publish(IEnumerable<int> sections, PlatformOverNodes platform)
    {
        foreach (var section in sections)
        {
            if (!_platforms.TryGetValue(section, out var platforms))
            {
                _platforms[section] = platforms = [];
            }

            platforms.Add(platform);
        }
    }

    private int TypeOf(JunctionEdge edge, PlatformCheck platforms) => edge.Section >= 0
        ? platforms.Sections[edge.Section].TypeId
        : _roads.Section(new(edge.ExistingId)).TypeId;

    private RoadProfileMode ProfileOf(JunctionEdge edge, PlatformCheck platforms) => edge.Section >= 0
        ? platforms.Sections[edge.Section].ProfileMode
        : _roads.Section(new(edge.ExistingId)).ProfileMode;

    private IEnumerable<int> SectionsOf(HashSet<RoadStop> stops) => _set.Edges
        .Where(edge => edge.Section >= 0 && (stops.Contains(edge.From) || stops.Contains(edge.To)))
        .Select(edge => edge.Section)
        .Distinct();

    // The sections of the plan that reach the nodes of the roads split in two that also end at these stops.
    private IEnumerable<int> SectionsSplittingRoadsAt(HashSet<RoadStop> stops)
    {
        var split = _set.Edges
            .Where(edge => edge.ExistingId != 0 && edge.SegmentId != edge.ExistingId)
            .Where(edge => stops.Contains(edge.From) || stops.Contains(edge.To))
            .Select(edge => edge.ExistingId)
            .ToHashSet();
        var ends = _set.Edges.Where(edge => split.Contains(edge.ExistingId))
            .SelectMany(edge => new[] { edge.From, edge.To })
            .ToHashSet();

        return SectionsOf(ends);
    }

    private ClassedReason ReasonOf(JunctionCause cause) => cause.Reason switch
    {
        JunctionLimits.AngleReason => NotBuildable(cause.Reason, SectionIdOf(cause.First), SectionIdOf(cause.Second)),
        JunctionLimits.BranchesReason => NotBuildable(cause.Reason, cause.First, cause.Second),

        // An overlap inside a junction has no other section to name.
        _ => NotBuildable(cause.Reason, 0, 0),
    };

    private static ClassedReason NotBuildable(string code, long first, long second) =>
        new(PlanPartClass.NotBuildable, new(code, checked((int)first), checked((int)second)));

    // The existing section a segment belongs to, or zero for a section of the plan.
    private long SectionIdOf(long segmentId) => _set.Edges.First(edge => edge.SegmentId == segmentId).ExistingId;

    private void AddReason(IEnumerable<int> sections, ClassedReason reason)
    {
        foreach (var section in sections)
        {
            if (!_reasons.TryGetValue(section, out var reasons))
            {
                _reasons[section] = reasons = [];
            }

            reasons.Add(reason);
        }
    }
}
