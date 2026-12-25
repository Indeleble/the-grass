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
internal readonly record struct PlanEdge(
    int Section, RoadStop From, RoadStop To, ReadOnlyMemory<Mm2> Axis, int WidthMm, Stroke Stroke, int TypeId);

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
    private readonly Dictionary<int, (Stroke Stroke, int TypeId)> _planSections = [];
    private readonly Dictionary<(RoadStop Node, long SegmentId), CurveCut> _curveCuts = [];

    public PlanJunctionSet(
        IRoadNetworkReader roads, IRoadRulesReader rules, IReadOnlyList<RoadStop> planStops, IReadOnlyList<PlanEdge> plan)
    {
        _roads = roads;
        _rules = rules;
        foreach (var edge in plan)
        {
            _planSections[edge.Section] = (edge.Stroke, edge.TypeId);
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
            Junctions = MergeNodes();
            neighbours = FusedNeighbours();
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
    public CurveBranches Curves { get; } = new();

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
    public bool IsCurveNode(RoadStop node) =>
        _edges.Any(edge => (edge.From == node || edge.To == node) && _curveCuts.ContainsKey((node, edge.SegmentId)));

    public long IdOf(RoadStop node) => node.Kind == RoadStopKind.ExistingNode ? node.EntityId : _newIds[node];

    // A normalised existing node keeps only its id.
    public Mm2 PositionOf(RoadStop stop) =>
        stop.Kind == RoadStopKind.ExistingNode ? _roads.Node(new RoadNodeId(stop.EntityId)).Position : stop.Position;

    /// <summary>
    /// The stops the build makes a node at. A stop that only pieces reusing a road reach splits nothing: the build
    /// makes its nodes at the ends of the pieces it lays (BuildRoadHandler).
    /// </summary>
    public static List<RoadStop> BuiltStops(IReadOnlyList<RoadStop> planStops, IReadOnlyList<PlanEdge> plan)
    {
        // Only looked up, never walked.
        var ends = plan.SelectMany(edge => new[] { edge.From, edge.To }).ToHashSet();

        return [.. planStops.Where(stop => stop.Kind != RoadStopKind.OnSection || ends.Contains(RoadPlanJunctions.Normal(stop)))];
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

    private CompoundJunction[] MergeNodes()
    {
        _byId.Clear();
        foreach (var node in _nodes)
        {
            _byId[IdOf(node)] = node;
        }

        _curveCuts.Clear();
        var junctionNodes = _nodes.Select(node => (Node: node, Branches: BranchesAt(node)))
            .Where(pair => pair.Branches.Length > 0 && !AddCurveCuts(pair.Node, pair.Branches))
            .Select(pair => new JunctionNode(IdOf(pair.Node), PositionOf(pair.Node), pair.Branches))
            .ToArray();

        return CompoundJunction.Merge(junctionNodes, _rules.JunctionShape, _rules.JunctionLimits);
    }

    // A node of two branches of one width whose tangents turn no more than a gentle turn of StraightStroke (CA-H077-2b)
    // is a node of a curve: it gets the cut its strips share instead of a junction. Decided in integers on the
    // tangents (TD-478), with the minimum radius of the type of each branch; where they differ, the larger one, the
    // strictest bound (CA-H036-1).
    private bool AddCurveCuts(RoadStop node, JunctionBranch[] branches)
    {
        if (branches.Length != 2 || branches[0].WidthMm != branches[1].WidthMm)
        {
            return false;
        }

        var position = PositionOf(node);
        var (first, second) = (
            new BranchAxis(position, TangentBranch(branches[0], position)),
            new BranchAxis(position, TangentBranch(branches[1], position)));
        var strictest = branches.Select(branch => TypeOf(EdgeOf(branch.SegmentId)))
            .MaxBy(type => _rules.Types[type].MinCurveRadiusMm);
        var curve = _rules.StrokeLimitsOf(strictest).Curve;
        if (!StraightStroke.IsGentleTurn(new(first.Heading, position, second.Heading), curve))
        {
            return false;
        }

        var cut = Mitre(position, first.Heading, second.Heading, branches[0].WidthMm);
        _curveCuts[(node, branches[0].SegmentId)] = cut;
        _curveCuts[(node, branches[1].SegmentId)] = new(cut.Left, cut.Right);

        return true;
    }

    // The branch along the line or arc of its stroke that ends at the node. The half of a short arc that StrokeNodes
    // cuts is sampled as one chord, a line to AxisBranch, which leaves the node by half the turn of that half.
    private JunctionBranch TangentBranch(JunctionBranch branch, Mm2 position)
    {
        var stroke = StrokeOf(EdgeOf(branch.SegmentId));
        var points = stroke.Points;
        var primitives = stroke.Primitives;
        if (points[0].Position == position)
        {
            return branch with { End = points[1].Position, SagittaMm = primitives[0].SagittaMm };
        }

        // Walked from its end, an arc bulges to the other side.
        return points[^1].Position == position
            ? branch with { End = points[^2].Position, SagittaMm = -primitives[^1].SagittaMm }
            : branch;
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

    private JunctionBranch[] BranchesAt(RoadStop node)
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

    private JunctionEdge EdgeOf(long segmentId) => _edges.First(edge => edge.SegmentId == segmentId);

    private Stroke StrokeOf(JunctionEdge edge) =>
        edge.Section >= 0 ? _planSections[edge.Section].Stroke : _roads.Section(new(edge.ExistingId)).Stroke;

    private int TypeOf(JunctionEdge edge) =>
        edge.Section >= 0 ? _planSections[edge.Section].TypeId : _roads.Section(new(edge.ExistingId)).TypeId;

    private IEnumerable<NearSection> SectionsAt(RoadStop node)
    {
        var id = new RoadNodeId(node.EntityId);

        return RoadPlanTopology.Near(_roads, _rules, [PositionOf(node)], 0)
            .Where(near => near.Section.Start == id || near.Section.End == id);
    }

    private NearSection Near(long sectionId)
    {
        var id = new RoadSectionId(sectionId);

        return new(_roads.Section(id), _roads.Axis(id));
    }
}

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
    private readonly Dictionary<int, List<JunctionPlatform>> _platforms = [];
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
        _platforms.TryGetValue(section, out var platforms) ? [.. platforms] : [];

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
            if (junction.Cause is { } cause)
            {
                // A neighbour of the plan has no branch of it: its reason goes to what split the road between.
                AddReason(sections.Count > 0 ? sections : SectionsSplittingRoadsAt([.. stops]), ReasonOf(cause));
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
        var reaching = _set.Edges.Where(edge => stops.Contains(edge.From) || stops.Contains(edge.To)).ToList();
        var maxRise = reaching.Min(edge => _rules.Elevation.MaxRisePpmByType[TypeOf(edge, platforms)]);
        if (platforms.Elevation.PlatformOf(junction, site, maxRise) is not { } platform)
        {
            return;
        }

        Publish(sections, platform.Published);
        _ramps.Add(platform.Cuts, platform.Published.Plane);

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

    private void Publish(IEnumerable<int> sections, JunctionPlatform platform)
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
