using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The rules of a roads plan (roads rules 1 and 5), the same for the preview and for the command handler
/// (ADR-0016 D8). One part per section of the plan, in its order.
/// </summary>
public sealed class RoadPlanEvaluator : IPlanEvaluator<RoadPlan>
{
    private readonly IRoadRulesReader _rules;

    public RoadPlanEvaluator(IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules;
    }

    public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(result);
        var checks = new RoadPlanChecks(plan, world, _rules);
        for (var i = 0; i < plan.Sections.Length; i++)
        {
            var reasons = checks.ReasonsOf(i);
            var cost = default(RoadWorkCost);

            // Terraforming is only asked about what could otherwise be built. A footbridge asks it nothing.
            if (ClassOf(reasons) != PlanPartClass.NotBuildable)
            {
                cost = checks.IsFootbridge(i) ? checks.FootbridgeCostOf(i) : EarthworksCostOf(checks, i, world, reasons);
            }

            var partClass = ClassOf(reasons);
            result.AddPart(partClass, [.. reasons.Select(reason => reason.Reason)]);

            // What cannot be built has no price.
            if (partClass != PlanPartClass.NotBuildable)
            {
                result.AddCost(RoadPlanCosts.Work, cost.Work.Milliseconds);
                result.AddCost(FootbridgePlan.WoodCost, cost.Wood.CubicCentimetres);
            }

            NoteWater(checks, i, world, result);
            NoteImpassableNow(checks, i, world, result);
        }
    }

    // Data, not a reason (roads rule 9): a road over water too deep to cross is built all the same.
    private void NoteImpassableNow(RoadPlanChecks checks, int section, IWorldReaders world, PlanEvaluation result)
    {
        if (!checks.IsFootbridge(section) && _rules.Wading is { } wading && world.Water is { } water
            && checks.WaterDepthUnder(section, water) is var depth && depth > wading.MaxWadeableDepthMm)
        {
            result.AddNote(new(SiteWaterState.ImpassableNowNote, section, depth));
        }
    }

    private static RoadWorkCost EarthworksCostOf(
        RoadPlanChecks checks, int section, IWorldReaders world, List<ClassedReason> reasons)
    {
        var (rejection, work) = checks.WorkOf(section, world);
        if (rejection != ReasonCode.None)
        {
            reasons.Add(ClassedReason.NotBuildable(RoadPlanReasons.EarthworksRejected, rejection.Id));
        }

        return new(work, default);
    }

    private static void NoteWater(RoadPlanChecks checks, int section, IWorldReaders world, PlanEvaluation result)
    {
        if (checks.IsFootbridge(section) && world.Water is { } water
            && checks.WaterDepthUnder(section, water) is > 0 and var depth)
        {
            result.AddNote(new(FootbridgePlan.WaterDepthNote, section, depth));
        }
    }

    /// <summary>One surface per section of the plan, in its order.</summary>
    public ImmutableArray<RoadSectionSurface> SurfacesOf(in RoadPlan plan, IWorldReaders world)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(world);
        var checks = new RoadPlanChecks(plan, world, _rules);

        return [.. Enumerable.Range(0, plan.Sections.Length).Select(checks.SurfaceOf)];
    }

    /// <summary>The pillars of each section of the plan, in its order: the ones the view draws.</summary>
    public ImmutableArray<ImmutableArray<FootbridgePier>> PiersOf(in RoadPlan plan, IWorldReaders world)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(world);
        var checks = new RoadPlanChecks(plan, world, _rules);

        return [.. Enumerable.Range(0, plan.Sections.Length).Select(checks.PiersOf)];
    }

    private static PlanPartClass ClassOf(List<ClassedReason> reasons) =>
        reasons.Count == 0 ? PlanPartClass.Buildable : reasons.Max(reason => reason.Class);
}

/// <summary>A reason and the class it gives its part.</summary>
internal readonly record struct ClassedReason(PlanPartClass Class, PlanReason Reason)
{
    public static ClassedReason Adjusted(string code, long id) =>
        new(PlanPartClass.Adjusted, new(code, checked((int)id)));

    public static ClassedReason Adjusted(string code, int original, int adjusted) =>
        new(PlanPartClass.Adjusted, new(code, original, adjusted));

    public static ClassedReason NotBuildable(string code, long value) =>
        new(PlanPartClass.NotBuildable, new(code, checked((int)value)));

    public static ClassedReason NotBuildable(string code, long first, long second) =>
        new(PlanPartClass.NotBuildable, new(code, checked((int)first), checked((int)second)));
}

/// <summary>Nodes, rings, reuse, overlaps and junctions of a resolved plan (roads rule 1).</summary>
internal sealed partial class RoadPlanChecks
{
    private readonly RoadPlan _asked;
    private readonly RoadPlan _plan;
    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly long _spacingSquared;
    private readonly ImmutableArray<RoadSectionTopology> _topology;
    private readonly List<RoadStop> _newStops;
    private readonly RoadSectionId?[][] _reused;
    private readonly List<(int Section, int Stop)> _pieces;
    private readonly Dictionary<(RoadStop, RoadStop), int> _pairs = [];
    private readonly RoadPlanElevation _elevation;
    private readonly RoadPlanJunctions _junctions;
    private readonly GridShape _shape;
    private readonly ITerrainReader _terrain;
    private readonly IRoadObstacleReader? _obstacles;

    public RoadPlanChecks(RoadPlan plan, IWorldReaders world, IRoadRulesReader rules)
    {
        var roads = world.Roads;
        _obstacles = world.Obstacles;
        _asked = plan;
        plan = FootbridgePlan.Normalised(RoadPlanLimits.Clamped(plan, rules), rules);
        _terrain = world.Terrain;
        _plan = plan;
        _roads = roads;
        _rules = rules;
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        _topology = RoadPlanTopology.Resolve(plan, roads, rules);
        _newStops = [.. _topology.SelectMany(section => section.Stops).Where(IsNew).DistinctBy(stop => stop.Identity)];
        _reused = [.. _topology.Select((topology, section) =>
            Enumerable.Range(0, topology.Stops.Length - 1).Select(stop => FindReused(section, stop)).ToArray())];
        _pieces = [.. NonReusedPieces()];
        foreach (var (section, stop) in _pieces)
        {
            var pair = PairOf(section, stop);
            _pairs[pair] = _pairs.GetValueOrDefault(pair) + 1;
        }

        var stops = _topology.SelectMany(section => section.Stops).ToList();
        // A ring of fewer than three nodes is no junction: min_ring already rejects it.
        var edges = _pieces.Where(piece => Piece(piece.Section, piece.Stop).Length >= 2 && !Ring(piece.Section, piece.Stop).Any())
            .Select(piece => new PlanEdge(
            piece.Section, Normal(StopOf(piece)), Normal(StopOf(piece with { Stop = piece.Stop + 1 })), Piece(piece.Section, piece.Stop),
            plan.Sections[piece.Section].WidthMm)).ToList();
        _shape = world.Terrain.Shape;
        _elevation = new RoadPlanElevation(plan, _topology, roads, rules, new GroundSurface(world.Terrain));
        _junctions = new RoadPlanJunctions(roads, rules, stops, edges, new(_elevation, plan.Sections));
    }

    /// <summary>The width a section is built with, within the range of its type.</summary>
    public int WidthOf(int section) => _plan.Sections[section].WidthMm;

    public List<ClassedReason> ReasonsOf(int section)
    {
        var topology = _topology[section];
        var reasons = topology.Stops.Where(stop => stop.IsJoinedNearby)
            .Select(stop => ClassedReason.Adjusted(RoadPlanReasons.JoinedNode, stop.EntityId))
            .Concat(topology.Stops.Where(IsNew).SelectMany(NodeSpacing))
            .ToList();
        for (var stop = 0; stop + 1 < topology.Stops.Length; stop++)
        {
            reasons.AddRange(PieceReasons(section, stop));
        }

        if (topology.Axis.Any(IsOffTheMap))
        {
            reasons.Add(ClassedReason.NotBuildable(RoadPlanReasons.OffMap, 0));
        }

        reasons.AddRange(_junctions.ReasonsOf(section));
        reasons.AddRange(FootbridgeReasonsOf(section));
        reasons.AddRange(RoadPlanLimits.ReasonsOf(
            _asked.Sections[section], _plan.Sections[section], _rules.Types[_plan.Sections[section].TypeId]));
        var reused = _reused[section].Select(road => road is not null).ToList();
        reasons.AddRange(_elevation.FaultsOf(section, _plan.Sections[section], topology, reused)
            .Select(fault => ClassedReason.NotBuildable(fault.Code, fault.FromMm, fault.ToMm)));
        reasons.AddRange(_elevation.AdjustmentsOf(section).Select(height => ClassedReason.Adjusted(
            RoadPlanReasons.AdjustedHeight, height.OriginalTenthMm, height.AdjustedTenthMm)));

        return [.. reasons.DistinctBy(IdentityOf)];
    }

    public RoadSectionSurface SurfaceOf(int section)
    {
        var source = StripSourceOf(section);
        // A footbridge leaves the ground as it is.
        if (source.Pieces.Count == 0 || IsFootbridge(section))
        {
            return new([], []);
        }

        return new(RoadPlanSurface.Strip(_shape, source, LevelAt(section)), _junctions.PlatformsOf(section));
    }

    private Func<Mm2, long, int> LevelAt(int section) => RoadPlanRamps.Over(
        _topology[section].Axis.AsMemory(),
        _junctions.RampsOf(section),
        _rules.Elevation.JunctionRampMm,
        _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]));

    private bool IsOffTheMap(Mm2 point) =>
        point.X < 0 || point.Z < 0
        || point.X > (long)_shape.WidthCells * GridResolve.CellSizeMm
        || point.Z > (long)_shape.HeightCells * GridResolve.CellSizeMm;

    // A T or an X on a section whose works are not over, or that is waiting to be replaced, is not built
    // (D78): splitting it would leave the parts waiting for the replacement and the new road without its junction.
    private IEnumerable<ClassedReason> CutsOfUnfinishedRoads(int section, int stop)
    {
        var ends = new[] { _topology[section].Stops[stop], _topology[section].Stops[stop + 1] };
        var cuts = ends.Where(end => end.Kind == RoadStopKind.OnSection)
            .Select(end => _roads.Section(new RoadSectionId(end.EntityId)));

        return cuts.Where(cut => cut.Condition.State is RoadSectionState.ConfirmedNotStarted
                or RoadSectionState.UnderConstruction or RoadSectionState.Blocked)
            .Select(cut => ClassedReason.NotBuildable(RoadPlanReasons.UnfinishedRoad, cut.Id.Value))
            .Concat(JoinsOfReplacedRoads(cuts, ends));
    }

    // A junction on a section being replaced, or at a node where it is the only live section, is left
    // without its road once the replacement ends the works (D78).
    private IEnumerable<ClassedReason> JoinsOfReplacedRoads(IEnumerable<RoadSection> cuts, RoadStop[] ends) =>
        cuts.Where(IsBeingReplaced)
            .Concat(ends.Where(end => end.Kind == RoadStopKind.ExistingNode).SelectMany(OnlyReplacedAt))
            .DistinctBy(replaced => replaced.Id)
            .Select(replaced => ClassedReason.NotBuildable(RoadPlanReasons.RoadBeingReplaced, replaced.Id.Value));

    private static bool IsBeingReplaced(RoadSection road) => road.Condition.State == RoadSectionState.BeingReplaced;

    private IEnumerable<RoadSection> OnlyReplacedAt(RoadStop node)
    {
        var id = new RoadNodeId(node.EntityId);
        var live = _roads.SectionsNear(new(node.Position.X - 1, node.Position.Z - 1), new(node.Position.X + 1, node.Position.Z + 1))
            .Select(_roads.Section)
            .Where(road => road.Start == id || road.End == id)
            .ToList();

        return live.All(IsBeingReplaced) ? live : [];
    }

    private StripSource StripSourceOf(int section) => new(
        _topology[section].Axis.AsMemory(),
        [.. _pieces.Where(piece => piece.Section == section && Piece(section, piece.Stop).Length >= 2)
            .Select(piece => Piece(section, piece.Stop))],
        _plan.Sections[section].WidthMm);

    // The two ends of a section may share their original height, never also the adjusted one.
    private static (PlanPartClass, string, int, int) IdentityOf(ClassedReason reason) =>
        (reason.Class, reason.Reason.Code, reason.Reason.Parameters[0], reason.Reason.Parameters.ElementAtOrDefault(1));

    private static bool IsNew(RoadStop stop) => stop.Kind != RoadStopKind.ExistingNode;

    private IEnumerable<ClassedReason> PieceReasons(int section, int stop)
    {
        if (Piece(section, stop).Length < 2)
        {
            return [];
        }

        if (_reused[section][stop] is { } reused)
        {
            return _roads.Section(reused) is { } road && IsBeingReplaced(road)
                ? [ClassedReason.NotBuildable(RoadPlanReasons.RoadBeingReplaced, reused.Value)]
                : [ClassedReason.Adjusted(RoadPlanReasons.ReusedRoad, reused.Value)];
        }

        return Ring(section, stop).Concat(Overlaps(section, stop)).Concat(CutsOfUnfinishedRoads(section, stop));
    }

    // Two nodes may be exactly the spacing apart, never less (rule 1).
    private IEnumerable<ClassedReason> NodeSpacing(RoadStop stop)
    {
        var near = RoadPlanTopology.Near(_roads, _rules, [stop.Position], 0);
        var existing = near.SelectMany(section => new[] { section.Section.Start, section.Section.End })
            .Distinct()
            .Select(_roads.Node)
            .Select(node => new RoadStop(RoadStopKind.ExistingNode, node.Position, node.Id.Value, null, false));

        return existing.Concat(_newStops)
            .Where(other => other.Identity != stop.Identity)
            .Select(other => RoadPlanTopology.SquaredDistance(other.Position, stop.Position))
            .Where(squared => squared < _spacingSquared)
            .Take(1)
            .Select(squared => ClassedReason.NotBuildable(RoadPlanReasons.NodeSpacing, (long)Exact.Root((UInt128)squared)));
    }

    private IEnumerable<(int Section, int Stop)> NonReusedPieces()
    {
        for (var section = 0; section < _topology.Length; section++)
        {
            for (var stop = 0; stop + 1 < _topology[section].Stops.Length; stop++)
            {
                if (_reused[section][stop] is null)
                {
                    yield return (section, stop);
                }
            }
        }
    }

    // A ring needs three nodes: a piece that closes on itself, or that joins two nodes another piece or an
    // existing section already joins, is not buildable (rule 1).
    private IEnumerable<ClassedReason> Ring(int section, int stop)
    {
        var (first, second) = PairOf(section, stop);
        if (first == second)
        {
            return [ClassedReason.NotBuildable(RoadPlanReasons.MinRing, 1)];
        }

        var twice = _pairs[(first, second)] > 1 || JoinedByTheNetwork(first, second);

        return twice ? [ClassedReason.NotBuildable(RoadPlanReasons.MinRing, 2)] : [];
    }

    // An existing section, once the plan splits it, joins each of its nodes to the next one along it.
    private bool JoinedByTheNetwork(RoadStop first, RoadStop second) =>
        RoadPlanTopology.Near(_roads, _rules, [PositionOf(first), PositionOf(second)], 0)
            .Select(NodesAlong)
            .Any(nodes => nodes.Zip(nodes.Skip(1)).Any(pair => pair == (first, second) || pair == (second, first)));

    private List<RoadStop> NodesAlong(NearSection near) => RoadPlanJunctions.NodesAlong(near, _newStops);

    // A normalised existing node keeps only its id.
    private Mm2 PositionOf(RoadStop stop) =>
        stop.Kind == RoadStopKind.ExistingNode ? _roads.Node(new RoadNodeId(stop.EntityId)).Position : stop.Position;

    private (RoadStop, RoadStop) PairOf(int section, int stop)
    {
        var stops = _topology[section].Stops;
        var (first, second) = (Normal(stops[stop]), Normal(stops[stop + 1]));

        return Order(first).CompareTo(Order(second)) <= 0 ? (first, second) : (second, first);
    }

    private static (RoadStopKind, long, int, int) Order(RoadStop stop) =>
        (stop.Kind, stop.EntityId, stop.Position.X, stop.Position.Z);

    private static RoadStop Normal(RoadStop stop) => RoadPlanJunctions.Normal(stop);

    private RoadStop StopOf((int Section, int Stop) piece) => _topology[piece.Section].Stops[piece.Stop];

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

    // Surfaces that touch without a common node overlap (rules 1 and 5).
    private IEnumerable<ClassedReason> Overlaps(int section, int stop)
    {
        var piece = Piece(section, stop);
        var ends = new[] { _topology[section].Stops[stop], _topology[section].Stops[stop + 1] };
        var width = _plan.Sections[section].WidthMm;

        var network = NearPiece(section, piece)
            .Where(near => !ends.Any(end => Shares(end, near.Section)))
            .Where(near => Touch(piece, near.Axis, (long)width + near.Section.WidthMm))
            .Select(near => ClassedReason.NotBuildable(RoadPlanReasons.Overlap, near.Section.Id.Value));

        return network.Concat(PlanOverlaps(section, stop));
    }

    // Two pieces of the plan overlap the same way; zero names a section of the plan itself.
    private IEnumerable<ClassedReason> PlanOverlaps(int section, int stop)
    {
        var piece = Piece(section, stop);
        var ends = new[] { Normal(StopOf((section, stop))), Normal(StopOf((section, stop + 1))) };
        var width = _plan.Sections[section].WidthMm;

        return _pieces.Where(other => other != (section, stop) && Piece(other.Section, other.Stop).Length >= 2)
            .Where(other => !ends.Contains(Normal(StopOf(other))) && !ends.Contains(Normal(StopOf(other with { Stop = other.Stop + 1 }))))
            .Where(other => Touch(piece, Piece(other.Section, other.Stop), (long)width + _plan.Sections[other.Section].WidthMm))
            .Take(1)
            .Select(_ => ClassedReason.NotBuildable(RoadPlanReasons.Overlap, 0));
    }

    private static bool Shares(RoadStop stop, RoadSection section) => stop.Kind switch
    {
        RoadStopKind.ExistingNode => stop.EntityId == section.Start.Value || stop.EntityId == section.End.Value,
        RoadStopKind.OnSection => stop.EntityId == section.Id.Value,
        _ => false,
    };

    // Two axes that do not cross are closest at a vertex of one of them.
    private static bool Touch(ReadOnlyMemory<Mm2> piece, ReadOnlyMemory<Mm2> other, long widthSum)
    {
        var limit = widthSum * widthSum;
        bool Within(ReadOnlyMemory<Mm2> axis, Mm2 vertex) =>
            4 * RoadPlanTopology.ClosestOn(axis, vertex).SquaredDistanceMm2 <= limit;

        return piece.ToArray().Any(vertex => Within(other, vertex)) || other.ToArray().Any(vertex => Within(piece, vertex));
    }

    private ReadOnlyMemory<Mm2> Piece(int section, int stop)
    {
        var topology = _topology[section];
        var from = topology.StopVertices[stop];

        return topology.Axis.AsMemory()[from..(topology.StopVertices[stop + 1] + 1)];
    }

    // What a piece can reuse or overlap: a road and a footbridge do neither with each other (rule 9).
    private List<NearSection> NearPiece(int section, ReadOnlyMemory<Mm2> piece) =>
        [.. RoadPlanTopology.Near(_roads, _rules, piece.Span, _plan.Sections[section].WidthMm)
            .Where(near => !FootbridgePlan.AreOnTwoLevels(_rules, _plan.Sections[section].TypeId, near.Section.TypeId))];
}
