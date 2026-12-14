using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>A piece of a plan section between two of its nodes, which are normalised stops.</summary>
internal readonly record struct PlanEdge(int Section, RoadStop From, RoadStop To, ReadOnlyMemory<Mm2> Axis, int WidthMm);

/// <summary>What the platforms of the junctions of a plan are checked with.</summary>
/// <param name="Sections">The sections of the plan.</param>
internal sealed record PlatformCheck(RoadPlanElevation Elevation, IReadOnlyList<RoadPlanSection> Sections);

/// <summary>
/// The junctions a plan makes or changes and the limits they break (roads rule 1; ADR-0016 D4): its nodes, the
/// existing nodes at the other end of the roads it splits or joins, and every road at them, fused by
/// <see cref="CompoundJunction.Merge"/>. Pure.
/// </summary>
internal sealed class RoadPlanJunctions
{
    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly List<Edge> _edges = [];
    private readonly Dictionary<int, List<ClassedReason>> _reasons = [];
    private readonly Dictionary<int, List<JunctionPlatform>> _platforms = [];
    private readonly RoadPlanRamps _ramps;

    public RoadPlanJunctions(
        IRoadNetworkReader roads, IRoadRulesReader rules, IReadOnlyList<RoadStop> planStops, IReadOnlyList<PlanEdge> plan,
        PlatformCheck platforms)
    {
        _roads = roads;
        _rules = rules;
        _ramps = new(plan);
        _edges.AddRange(plan.Select((edge, i) => new Edge(
            CompoundJunction.ProvisionalId(i), edge.From, edge.To, edge.Axis, edge.WidthMm, edge.Section, 0)));
        var nodes = planStops.Select(Normal).Distinct().ToList();
        AddExistingRoads(nodes, planStops);
        FindCauses(nodes, planStops, platforms);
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
            .OrderBy(stop => RoadPlanTopology.ClosestOn(near.Axis, stop.Position).LengthAlongMm)
            .ThenBy(stop => stop.Position.X)
            .ThenBy(stop => stop.Position.Z);

        return [ExistingStop(near.Section.Start), .. added, ExistingStop(near.Section.End)];
    }

    // Only what makes the node the same one counts.
    public static RoadStop Normal(RoadStop stop) =>
        new(stop.Identity.Kind, stop.Identity.Position, stop.Identity.EntityId, null, false);

    private static RoadStop ExistingStop(RoadNodeId id) => new(RoadStopKind.ExistingNode, default, id.Value, null, false);

    // The roads of the network at the nodes of the plan, split where the plan adds a node on them, and those at
    // the nodes at their other end, which a new junction may fuse with.
    private void AddExistingRoads(List<RoadStop> nodes, IReadOnlyList<RoadStop> planStops)
    {
        var split = new SortedSet<long>(nodes.Where(node => node.Kind == RoadStopKind.OnSection).Select(node => node.EntityId));
        var joined = nodes.Where(node => node.Kind == RoadStopKind.ExistingNode).ToList();
        var sections = new SortedDictionary<long, NearSection>();
        foreach (var near in joined.SelectMany(SectionsAt).Concat(split.Select(Near)))
        {
            sections[near.Section.Id.Value] = near;
        }

        var neighbours = new List<RoadStop>();
        foreach (var near in sections.Values)
        {
            var along = NodesAlong(near, planStops);
            AddSplitRoad(near, along);
            neighbours.AddRange(new[] { along[0], along[^1] }.Where(stop => !nodes.Contains(stop)));
        }

        foreach (var neighbour in neighbours.Distinct().ToList())
        {
            nodes.Add(neighbour);
            foreach (var near in SectionsAt(neighbour).Where(near => !sections.ContainsKey(near.Section.Id.Value)))
            {
                sections[near.Section.Id.Value] = near;
                AddSplitRoad(near, [ExistingStop(near.Section.Start), ExistingStop(near.Section.End)]);
            }
        }
    }

    private void AddSplitRoad(NearSection near, List<RoadStop> along)
    {
        var whole = along.Count == 2;
        var lengths = along.Select(stop => RoadPlanTopology.ClosestOn(near.Axis, PositionOf(stop)).LengthAlongMm).ToArray();
        for (var i = 0; i + 1 < along.Count; i++)
        {
            var id = whole ? near.Section.Id.Value : CompoundJunction.ProvisionalId(_edges.Count);
            var axis = SubAxis(near.Axis, PositionOf(along[i]), lengths[i], PositionOf(along[i + 1]), lengths[i + 1]);
            _edges.Add(new(id, along[i], along[i + 1], axis, near.Section.WidthMm, -1, near.Section.Id.Value));
        }
    }

    // The vertices of an axis strictly between two points along it, with those points at its ends.
    private static Mm2[] SubAxis(ReadOnlyMemory<Mm2> axis, Mm2 from, long fromMm, Mm2 to, long toMm)
    {
        var inner = axis.ToArray().Where(vertex =>
        {
            var along = RoadPlanTopology.ClosestOn(axis, vertex).LengthAlongMm;

            return along > fromMm && along < toMm;
        });

        return [from, .. inner, to];
    }

    private void FindCauses(List<RoadStop> nodes, IReadOnlyList<RoadStop> planStops, PlatformCheck platforms)
    {
        var newIds = nodes.Where(node => node.Kind != RoadStopKind.ExistingNode)
            .Select((node, i) => (node, CompoundJunction.ProvisionalId(i)))
            .ToDictionary(pair => pair.node, pair => pair.Item2);
        long IdOf(RoadStop node) => node.Kind == RoadStopKind.ExistingNode ? node.EntityId : newIds[node];

        var junctionNodes = nodes.Select(node => new JunctionNode(IdOf(node), PositionOf(node), BranchesAt(node)))
            .Where(node => node.Branches.Length > 0)
            .ToArray();
        var byId = nodes.ToDictionary(IdOf);
        foreach (var junction in CompoundJunction.Merge(junctionNodes, _rules.JunctionShape, _rules.JunctionLimits))
        {
            var stops = junction.NodeIds.ToArray().Select(id => byId[id]).ToList();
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
            ? node with { Position = PositionOf(node), HeightTenthMm = _roads.Node(new(node.EntityId)).HeightTenthMm }
            : planStops.Where(stop => Normal(stop) == node).OrderBy(stop => stop.HeightTenthMm is null).First();
        var reaching = _edges.Where(edge => stops.Contains(edge.From) || stops.Contains(edge.To)).ToList();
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

    private int TypeOf(Edge edge, PlatformCheck platforms) => edge.Section >= 0
        ? platforms.Sections[edge.Section].TypeId
        : _roads.Section(new(edge.ExistingId)).TypeId;

    private RoadProfileMode ProfileOf(Edge edge, PlatformCheck platforms) => edge.Section >= 0
        ? platforms.Sections[edge.Section].ProfileMode
        : _roads.Section(new(edge.ExistingId)).ProfileMode;

    private JunctionBranch[] BranchesAt(RoadStop node)
    {
        var position = PositionOf(node);
        var branches = new List<JunctionBranch>();
        foreach (var edge in _edges.Where(edge => edge.From != edge.To))
        {
            var span = edge.Axis.Span;
            var next = edge.From == node ? span[1] : edge.To == node ? span[^2] : position;
            if (next != position)
            {
                // [PREGUNTA: aplicada la recomendada] An arc leaves the node along its first chord, as sampled.
                branches.Add(new(edge.SegmentId, next, edge.WidthMm));
            }
        }

        return [.. branches];
    }

    private IEnumerable<int> SectionsOf(HashSet<RoadStop> stops) => _edges
        .Where(edge => edge.Section >= 0 && (stops.Contains(edge.From) || stops.Contains(edge.To)))
        .Select(edge => edge.Section)
        .Distinct();

    // The sections of the plan that reach the nodes of the roads split in two that also end at these stops.
    private IEnumerable<int> SectionsSplittingRoadsAt(HashSet<RoadStop> stops)
    {
        var split = _edges
            .Where(edge => edge.ExistingId != 0 && edge.SegmentId != edge.ExistingId)
            .Where(edge => stops.Contains(edge.From) || stops.Contains(edge.To))
            .Select(edge => edge.ExistingId)
            .ToHashSet();
        var ends = _edges.Where(edge => split.Contains(edge.ExistingId))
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
    private long SectionIdOf(long segmentId) => _edges.First(edge => edge.SegmentId == segmentId).ExistingId;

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

    // A normalised existing node keeps only its id.
    private Mm2 PositionOf(RoadStop stop) =>
        stop.Kind == RoadStopKind.ExistingNode ? _roads.Node(new RoadNodeId(stop.EntityId)).Position : stop.Position;

    /// <param name="Section">The plan section it is a piece of, or -1 for a road of the network.</param>
    /// <param name="ExistingId">The existing section it is or is a part of, or zero.</param>
    private readonly record struct Edge(
        long SegmentId, RoadStop From, RoadStop To, ReadOnlyMemory<Mm2> Axis, int WidthMm, int Section, long ExistingId);
}
