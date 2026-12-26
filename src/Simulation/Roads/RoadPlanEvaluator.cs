using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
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
        EvaluateFirst(plan.Sections.Length, plan, world, result, null);
    }

    /// <summary>Only the parts of the first sections of the plan, for a command that lays others with them.</summary>
    /// <param name="against">Why the command cannot be done as a whole, if it cannot.</param>
    internal void EvaluateFirst(
        int count, RoadPlan plan, IWorldReaders world, PlanEvaluation result, ClassedReason? against)
    {
        var checks = new RoadPlanChecks(plan, world, _rules);
        for (var i = 0; i < count; i++)
        {
            var reasons = checks.ReasonsOf(i);
            if (against is { } reason && ClassOf(reasons) != PlanPartClass.NotBuildable)
            {
                reasons.Add(reason);
            }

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
    private readonly RoadPlanGraph _graph;
    private readonly RoadPlan _asked;
    private readonly RoadPlan _plan;
    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly long _spacingSquared;
    private readonly ImmutableArray<RoadSectionTopology> _topology;
    private readonly IReadOnlyList<RoadStop> _builtNewStops;
    private readonly RoadSectionId?[][] _reused;
    private readonly IReadOnlyList<(int Section, int Stop)> _pieces;
    private readonly RoadPlanElevation _elevation;
    private readonly PlanJunctionSet _set;
    private readonly RoadPlanJunctions _junctions;
    private readonly GridShape _shape;
    private readonly ITerrainReader _terrain;
    private readonly IRoadObstacleReader? _obstacles;

    // Looked up, never iterated.
    private readonly Dictionary<(int First, int Width), RowScan> _rowScans = [];
    private int[]? _rowFirsts;

    public RoadPlanChecks(RoadPlan plan, IWorldReaders world, IRoadRulesReader rules)
    {
        var roads = world.Roads;
        _obstacles = world.Obstacles;
        _graph = new RoadPlanGraph(plan, roads, rules);
        _asked = _graph.Asked;
        _plan = _graph.Plan;
        _terrain = world.Terrain;
        _roads = roads;
        _rules = rules;
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        _topology = _graph.Topology;
        _builtNewStops = PlanJunctionSet.BuiltStops(_graph.NewStops, _graph.Edges);
        _reused = _graph.Reused;
        _pieces = _graph.Pieces;
        _shape = world.Terrain.Shape;
        _elevation = new RoadPlanElevation(_plan, _topology, roads, rules, new GroundSurface(world.Terrain));
        _set = new PlanJunctionSet(roads, rules, _graph.Stops, _graph.Edges);
        _junctions = new RoadPlanJunctions(_set, _graph.Stops, _graph.Edges, new(_elevation, _plan.Sections));
    }

    /// <summary>
    /// How many times the axis of a row of pieces joined by nodes of curves was scanned for coming back on itself:
    /// what the cost of the overlaps of the plan grows with (previa r612, M1).
    /// </summary>
    internal int RowScans { get; private set; }

    /// <summary>The width a section is built with, within the range of its type.</summary>
    public int WidthOf(int section) => _plan.Sections[section].WidthMm;

    public List<ClassedReason> ReasonsOf(int section)
    {
        var topology = _topology[section];
        var reasons = topology.Stops.Where(stop => stop.IsJoinedNearby)
            .Select(stop => ClassedReason.Adjusted(RoadPlanReasons.JoinedNode, stop.EntityId))
            .Concat(topology.Stops.Where(IsBuiltNew).SelectMany(NodeSpacing))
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
        reasons.AddRange(RoadPlanLimits.ReasonsOf(_asked.Sections[section], _plan.Sections[section], _rules));
        var reused = _reused[section].Select(road => road is not null).ToList();
        reasons.AddRange(_elevation.FaultsOf(section, _plan.Sections[section], topology, reused)
            .Select(fault => ClassedReason.NotBuildable(fault.Code, fault.FromMm, fault.ToMm)));
        reasons.AddRange(RampFaultsOf(section));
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

    // The profile keeps to the slope of its type (rule 3), and so must the ramps that join it to the platforms;
    // a footbridge lays no ramps.
    private IEnumerable<ClassedReason> RampFaultsOf(int section) => IsFootbridge(section)
        ? []
        : RoadPlanRamps.TooSteep(
                _topology[section].Axis.AsMemory(),
                _junctions.RampsOf(section),
                new(
                    _rules.Elevation.JunctionRampMm,
                    _elevation.MaxRiseOf(_plan.Sections[section]),
                    _plan.Sections[section].WidthMm),
                _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]))
            .Select(ramp => ClassedReason.NotBuildable(RoadPlanReasons.RampTooSteep, ramp.FromMm, ramp.ToMm));

    private bool IsOffTheMap(Mm2 point) =>
        point.X < 0 || point.Z < 0
        || point.X > (long)_shape.WidthCells * GridResolve.CellSizeMm
        || point.Z > (long)_shape.HeightCells * GridResolve.CellSizeMm;

    // A T or an X on a section whose works have begun, or that is waiting to be replaced, is not built (D78): splitting
    // it would leave the parts waiting for the replacement and the new road without its junction. One not begun is
    // split, and its order with it (roads rule 11), unless it is what replaces another section.
    // [PREGUNTA: aplicada la recomendada] That one stays: which of its parts would retire the old section is not decided.
    private IEnumerable<ClassedReason> CutsOfUnfinishedRoads(int section, int stop)
    {
        var ends = new[] { _topology[section].Stops[stop], _topology[section].Stops[stop + 1] };
        var cuts = ends.Where(end => end.Kind == RoadStopKind.OnSection)
            .Select(end => _roads.Section(new RoadSectionId(end.EntityId)));

        return cuts.Where(cut => cut.Condition.State is RoadSectionState.UnderConstruction or RoadSectionState.Blocked
                || (cut.Condition.State == RoadSectionState.ConfirmedNotStarted && IsReplacing(cut)))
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

    // A capture does not say what replaces what, but a replacement keeps the road and the other node of the old section.
    private bool IsReplacing(RoadSection works) => new[] { works.Start, works.End }
        .SelectMany(node => RoadTerraformingRequest.SectionsEndingAt(_roads, node))
        .Any(road => IsBeingReplaced(road) && road.Road == works.Road);

    private static bool IsBeingReplaced(RoadSection road) => road.Condition.State == RoadSectionState.BeingReplaced;

    private IEnumerable<RoadSection> OnlyReplacedAt(RoadStop node)
    {
        var live = RoadTerraformingRequest.SectionsEndingAt(_roads, new(node.EntityId));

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

    // Only the nodes the build makes keep the spacing (CA-H061-2).
    private bool IsBuiltNew(RoadStop stop) => _builtNewStops.Any(built => built.Identity == stop.Identity);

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

        var ring = Ring(section, stop).ToList();

        return ring.Concat(ring.Count > 0 ? [] : SelfOverlap(section, stop))
            .Concat(Overlaps(section, stop)).Concat(CutsOfUnfinishedRoads(section, stop));
    }

    // A piece that comes back within its width of itself without a node there overlaps itself, where
    // RoadPlanPieces cuts its strip (CA-H065a-2). A piece with a ring comes back to its own node or to one close by,
    // which min_ring already says.
    private IEnumerable<ClassedReason> SelfOverlap(int section, int stop) =>
        AxisSelfOverlap.Find(Piece(section, stop).Span, _plan.Sections[section].WidthMm) is null
            ? []
            : [ClassedReason.NotBuildable(RoadPlanReasons.SelfOverlap, 0)];

    // Two nodes may be exactly the spacing apart, never less (rule 1).
    private IEnumerable<ClassedReason> NodeSpacing(RoadStop stop)
    {
        var near = RoadPlanTopology.Near(_roads, _rules, [stop.Position], 0);
        var existing = near.SelectMany(section => new[] { section.Section.Start, section.Section.End })
            .Distinct()
            .Select(_roads.Node)
            .Select(node => new RoadStop(RoadStopKind.ExistingNode, node.Position, node.Id.Value, null, false));

        return existing.Concat(_builtNewStops)
            .Where(other => other.Identity != stop.Identity)
            .Select(other => RoadPlanTopology.SquaredDistance(other.Position, stop.Position))
            .Where(squared => squared < _spacingSquared)
            .Take(1)
            .Select(squared => ClassedReason.NotBuildable(RoadPlanReasons.NodeSpacing, (long)Exact.Root((UInt128)squared)));
    }

    private IEnumerable<ClassedReason> Ring(int section, int stop) => _graph.Ring(section, stop);

    // A normalised existing node keeps only its id.
    private Mm2 PositionOf(RoadStop stop) =>
        stop.Kind == RoadStopKind.ExistingNode ? _roads.Node(new RoadNodeId(stop.EntityId)).Position : stop.Position;

    private static RoadStop Normal(RoadStop stop) => RoadPlanJunctions.Normal(stop);

    private RoadStop StopOf((int Section, int Stop) piece) => _graph.StopOf(piece);

    // Surfaces that touch without a common node overlap (rules 1 and 5).
    private IEnumerable<ClassedReason> Overlaps(int section, int stop)
    {
        var piece = Piece(section, stop);
        var ends = new[] { _topology[section].Stops[stop], _topology[section].Stops[stop + 1] };
        var width = _plan.Sections[section].WidthMm;

        var network = NearPiece(section, piece)
            .Where(near => !ends.Any(end => Shares(end, near.Section)))
            .Where(near => Touch(piece, near.Axis, (long)width + near.Section.WidthMm))
            .Where(near => TouchPastTheirCuts((section, stop), near.Section.Id))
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
            .Where(other => RunOverlaps((section, stop), other, width) is { } overlaps
                ? overlaps
                : Touch(piece, Piece(other.Section, other.Stop), (long)width + _plan.Sections[other.Section].WidthMm)
                    && TouchPastTheirCuts((section, stop), other))
            .Take(1)
            .Select(_ => ClassedReason.NotBuildable(RoadPlanReasons.Overlap, 0));
    }

    // Roads of one junction only overlap past where its platform ends on each of them (story 079b). A road of the network
    // is in the set whole or in the parts the plan splits it into; one that is not there is a branch of no junction.
    private bool TouchPastTheirCuts((int Section, int Stop) piece, RoadSectionId road)
    {
        var parts = _set.Edges.Where(edge => edge.ExistingId == road.Value).ToList();

        return EdgeOf(piece) is not { } edge || parts.Count == 0 || parts.Exists(part => _set.Curves.Touch(edge, part));
    }

    private bool TouchPastTheirCuts((int Section, int Stop) piece, (int Section, int Stop) other) =>
        EdgeOf(piece) is not { } edge || EdgeOf(other) is not { } second || _set.Curves.Touch(edge, second);

    // The road of a piece among those of the junctions; null for one with a ring of fewer than three nodes.
    private JunctionEdge? EdgeOf((int Section, int Stop) piece)
    {
        var (from, to) = (Normal(StopOf(piece)), Normal(StopOf(piece with { Stop = piece.Stop + 1 })));

        return _set.Edges.Where(edge => edge.Section == piece.Section && edge.From == from && edge.To == to)
            .Select(edge => (JunctionEdge?)edge)
            .FirstOrDefault();
    }

    // Pieces in a row joined by nodes of curves are one stroke split by StrokeNodes (story 078): between two of them
    // only their axis comes back on itself, as in one piece (SelfOverlap), and their bands touch where it turns.
    // Whether the axis from one to the other comes back on itself, or null when they are not in such a row.
    private bool? RunOverlaps((int Section, int Stop) piece, (int Section, int Stop) other, int width)
    {
        var (from, to) = (IndexOfPiece(piece), IndexOfPiece(other));
        (from, to) = (Math.Min(from, to), Math.Max(from, to));
        var first = RowFirsts()[to];
        if (first > from)
        {
            return null;
        }

        return ScanOf(first, width).Overlaps(from - first, to - first) && ComesBackPastItsCuts(from, to, width);
    }

    private bool ComesBackPastItsCuts(int from, int to, int width)
    {
        var row = Enumerable.Range(from, to - from + 1).Select(k => EdgeOf(_pieces[k])).ToList();

        return row.Contains(null) || _set.Curves.ComesBackOnItself([.. row.Select(edge => edge!.Value)], width);
    }

    // The index in _pieces of the first piece of the row of each piece.
    private int[] RowFirsts()
    {
        if (_rowFirsts is null)
        {
            _rowFirsts = new int[_pieces.Count];
            for (var k = 1; k < _pieces.Count; k++)
            {
                _rowFirsts[k] = IsJoinedByACurveNode(_pieces[k - 1], _pieces[k]) ? _rowFirsts[k - 1] : k;
            }
        }

        return _rowFirsts;
    }

    private bool IsJoinedByACurveNode((int Section, int Stop) before, (int Section, int Stop) next)
    {
        var joint = Normal(StopOf(before with { Stop = before.Stop + 1 }));

        return joint == Normal(StopOf(next)) && _set.IsCurveNode(joint);
    }

    // The axis of a row is scanned once for each width it is asked with, not once per pair of its pieces (previa
    // r612, M1): a stroke of ten clicks split at its turns has some 20 pieces and 300 vertices.
    private RowScan ScanOf(int first, int width)
    {
        if (!_rowScans.TryGetValue((first, width), out var scan))
        {
            scan = RowScan.Of(RowPieces(first), width);
            _rowScans.Add((first, width), scan);
            RowScans++;
        }

        return scan;
    }

    private List<ReadOnlyMemory<Mm2>> RowPieces(int first)
    {
        var rows = RowFirsts();
        var pieces = new List<ReadOnlyMemory<Mm2>>();
        for (var k = first; k < _pieces.Count && rows[k] == first; k++)
        {
            pieces.Add(Piece(_pieces[k].Section, _pieces[k].Stop));
        }

        return pieces;
    }

    private int IndexOfPiece((int Section, int Stop) piece)
    {
        var index = 0;
        while (_pieces[index] != piece)
        {
            index++;
        }

        return index;
    }

    internal static bool Shares(RoadStop stop, RoadSection section) => stop.Kind switch
    {
        RoadStopKind.ExistingNode => stop.EntityId == section.Start.Value || stop.EntityId == section.End.Value,
        RoadStopKind.OnSection => stop.EntityId == section.Id.Value,
        _ => false,
    };

    // Two axes that do not cross are closest at a vertex of one of them.
    internal static bool Touch(ReadOnlyMemory<Mm2> piece, ReadOnlyMemory<Mm2> other, long widthSum)
    {
        var limit = widthSum * widthSum;
        bool Within(ReadOnlyMemory<Mm2> axis, Mm2 vertex) =>
            4 * RoadPlanTopology.ClosestOn(axis, vertex).SquaredDistanceMm2 <= limit;

        return piece.ToArray().Any(vertex => Within(other, vertex)) || other.ToArray().Any(vertex => Within(piece, vertex));
    }

    private ReadOnlyMemory<Mm2> Piece(int section, int stop) => _graph.Piece(section, stop);

    private List<NearSection> NearPiece(int section, ReadOnlyMemory<Mm2> piece) => _graph.NearPiece(section, piece);
}
