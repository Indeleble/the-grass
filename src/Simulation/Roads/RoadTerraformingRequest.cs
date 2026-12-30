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

/// <summary>A future section of the network: what a plan builds between two of its nodes, and what it asks of
/// terraforming for it (roads rule 6).</summary>
/// <param name="Under">The nodes under its platforms, which its own ends may not be: close junctions are one.</param>
internal readonly record struct PlannedPiece(
    RoadStop From,
    RoadStop To,
    ReadOnlyMemory<Mm2> Axis,
    int FromHeightTenthMm,
    int ToHeightTenthMm,
    RoadSectionSurface Surface,
    long AreaMm2,
    ImmutableArray<RoadStop> Under)
{
    /// <summary>Its ends, and after them the other nodes whose roads its order goes with.</summary>
    public IEnumerable<RoadStop> Nodes => new[] { From, To }.Concat(Under).DistinctBy(stop => stop.Identity);
}

internal static class RoadTerraformingRequest
{
    /// <summary>The cells whose centre is no farther from a node than the radius, in ascending order.</summary>
    public static RoadNodeCells NodeCells(GridShape shape, int radiusMm, long nodeId, Mm2 position)
    {
        var radiusSquared = (long)radiusMm * radiusMm;
        var cells = ImmutableArray.CreateBuilder<CellIndex>();
        var (west, east) = Range(position.X, radiusMm, shape.WidthCells);
        var (north, south) = Range(position.Z, radiusMm, shape.HeightCells);
        for (var row = north; row <= south; row++)
        {
            for (var column = west; column <= east; column++)
            {
                const int Half = GridResolve.CellSizeMm / 2;
                var centre = new Mm2((column * GridResolve.CellSizeMm) + Half, (row * GridResolve.CellSizeMm) + Half);
                if (RoadPlanTopology.SquaredDistance(centre, position) <= radiusSquared)
                {
                    cells.Add(shape.IndexOf(new(column, row)));
                }
            }
        }

        return new(nodeId, cells.ToImmutable());
    }

    /// <summary>The node with the cells of the platforms laid at it, which every road of the junction takes to the same
    /// level.</summary>
    public static RoadNodeCells WithPlatforms(RoadNodeCells node, IEnumerable<JunctionPlatform> platforms) => node with
    {
        Cells =
        [
            .. node.Cells.Concat(platforms.Where(platform => Holds(platform, node)).SelectMany(platform => platform.Cells))
                .Distinct()
                .OrderBy(cell => cell.Value),
        ],
    };

    /// <summary>The cells of a node of the network a new piece ends at or lays a platform over, shared with the roads
    /// there whose works are not over.</summary>
    public static RoadNodeCells JoinedNodeCells(
        IRoadNetworkReader roads, RoadNodeCells node, GridShape shape, RoadSectionSurface piece) => SharedNodeCells(
        node,
        piece,
        SectionsEndingAt(roads, new(node.NodeId))
            .Where(road => IsNotOver(road.Condition.State))
            .SelectMany(road => RoadPlanSurface.StripCells(shape, roads.Axis(road.Id), road.WidthMm)));

    /// <summary>
    /// The cells of a node a piece ends at or lays a platform over, for the orders of the roads there: with those of its
    /// platform and those under both the piece and another road there. At a corner of two roads, which has no platform,
    /// their strips meet past half the widest road.
    /// </summary>
    public static RoadNodeCells SharedNodeCells(RoadNodeCells node, RoadSectionSurface piece, IEnumerable<CellIndex> others)
    {
        var joined = WithPlatforms(node, piece.Platforms);
        var ofTheOthers = others.ToHashSet();

        return joined with
        {
            Cells =
            [
                .. joined.Cells.Concat(piece.Strip.Select(cell => cell.Cell).Where(ofTheOthers.Contains))
                    .Distinct()
                    .OrderBy(cell => cell.Value),
            ],
        };
    }

    /// <summary>The live sections of the network with an end at the node.</summary>
    public static IReadOnlyList<RoadSection> SectionsEndingAt(IRoadNetworkReader roads, RoadNodeId node)
    {
        var at = roads.Node(node).Position;

        return [.. roads.SectionsNear(new(at.X - 1, at.Z - 1), new(at.X + 1, at.Z + 1))
            .Select(roads.Section)
            .Where(road => road.Start == node || road.End == node)];
    }

    /// <summary>The branches of a node of the network, which is a junction with
    /// <see cref="CompoundJunction.FewestBranchesOfAJunction"/> of them: a section being replaced and the works that take its
    /// place there are one, that of the works. A capture does not say what replaces what, but the works keep the road of the
    /// old section.</summary>
    public static IReadOnlyList<RoadSection> BranchesAt(IRoadNetworkReader roads, RoadNodeId node)
    {
        var ending = SectionsEndingAt(roads, node);
        var ofTheWorks = ending.Where(road => IsNotOver(road.Condition.State)).Select(road => road.Road).ToHashSet();

        return [.. ending.Where(road =>
            road.Condition.State != RoadSectionState.BeingReplaced || !ofTheWorks.Contains(road.Road))];
    }

    /// <summary>Whether a section is drawn the same in both states, and so is what is around it: all that
    /// <see cref="BranchesAt"/> reads of a state.</summary>
    public static bool AreDrawnTheSame(RoadSectionState one, RoadSectionState other) =>
        RoadSectionTransitions.IsFinal(one) == RoadSectionTransitions.IsFinal(other)
        && (one == RoadSectionState.BeingReplaced) == (other == RoadSectionState.BeingReplaced)
        && IsNotOver(one) == IsNotOver(other);

    /// <summary>The nodes of the network the pieces lay a platform at: those they end at and those close to them.</summary>
    public static IEnumerable<RoadNodeId> JunctionsJoinedBy(
        IReadOnlyList<PlannedPiece> pieces, IRoadNetworkReader roads, GridShape shape, IRoadRulesReader rules) => pieces
        .SelectMany(piece => piece.Nodes
            .Where(stop => stop.Kind == RoadStopKind.ExistingNode)
            .Select(stop => (Node: new RoadNodeId(stop.EntityId), piece.Surface.Platforms)))
        .Where(end => !end.Platforms.IsEmpty)
        .Where(end => NodeCells(shape, rules.MaxRoadWidthMm / 2, end.Node.Value, roads.Node(end.Node).Position) is var cells
            && end.Platforms.Any(platform => Holds(platform, cells)))
        .Select(end => end.Node)
        .Distinct();

    /// <summary>The roads at the node whose works have not begun; a footbridge has none on the ground.</summary>
    public static IEnumerable<RoadSection> UnbegunAt(IRoadNetworkReader roads, IRoadRulesReader rules, RoadNodeId node) =>
        SectionsEndingAt(roads, node).Where(road => road.Condition.State == RoadSectionState.ConfirmedNotStarted
            && road.TypeId != rules.Footbridge?.TypeId);

    /// <summary>Those of <see cref="UnbegunAt"/> that can give up their order for another one: one whose order has begun, or
    /// will not go on, keeps it.</summary>
    public static IEnumerable<RoadSection> AbleToAskAgainAt(
        RoadNetwork network, IRoadWorkOrderReader orders, IRoadRulesReader rules, RoadNodeId node) =>
        UnbegunAt(network, rules, node).Where(road => network.WorkOrderOf(road.Id) is not { } order
            || (orders.TryGetState(order, out var state) && state == WorkOrderState.ConfirmedNotStarted));

    /// <summary>Whether the platform is the one laid at the node.</summary>
    public static bool Holds(JunctionPlatform platform, RoadNodeCells node) => platform.Cells.Any(node.Cells.Contains);

    private static bool IsNotOver(RoadSectionState state) =>
        state is RoadSectionState.ConfirmedNotStarted or RoadSectionState.UnderConstruction or RoadSectionState.Blocked;

    private static (int First, int Last) Range(int at, int radiusMm, int cells) => (
        Math.Max(0, (at - radiusMm) / GridResolve.CellSizeMm),
        Math.Min(cells - 1, (at + radiusMm) / GridResolve.CellSizeMm));
}

/// <summary>A node a piece or a part reaches, by the identifier it has or will have.</summary>
internal readonly record struct PlannedNode(long Id, Mm2 Position);

/// <summary>What is left of a section between two of the nodes it has once a plan splits it.</summary>
internal sealed record CutPart(PlannedNode From, PlannedNode To, Mm2[] Axis);

/// <summary>
/// What a build reads to ask for its orders, before it changes the network: the roads it splits and those not begun at a
/// node of the network it makes a junction, the orders they give up, and what its own pieces ask for. For the parts of the
/// first and for the second it also says what they ask if they cannot be planned again over the network the build leaves:
/// what their orders asked for, with the new platforms.
/// </summary>
/// <param name="nodes">The node of each stop a piece ends at. Only looked up, except for the cuts, which are sorted.
/// </param>
internal sealed class BuildRequests(
    RoadNetwork network, IRoadWorkOrderReader orders, GridShape shape, IRoadRulesReader rules, IReadOnlyList<PlannedPiece> pieces,
    IReadOnlyDictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), PlannedNode> nodes)
{
    private PlannedNode[]? _known;

    private PlannedNode[] Known => _known ??= UnderOf();

    /// <summary>The sections the pieces cut, by ascending id.</summary>
    public IReadOnlyList<RoadSectionId> Cuts { get; } = CutsOf(nodes.Keys);

    /// <summary>Those of <see cref="Cuts"/> whose works have not begun, as the plan found them: splitting them changes
    /// their state.</summary>
    public IReadOnlyList<RoadSectionId> CutsNotStarted { get; } = [.. NotStarted(network, CutsOf(nodes.Keys))];

    /// <summary>The sections not cut, by ascending id, whose works have not begun and which end where a piece lays a
    /// platform: if only the piece took the ground to it, their strips would stay at the level of their own.</summary>
    public IReadOnlyList<RoadSectionId> Joined { get; } = JoinedBy(network, orders, shape, rules, pieces);

    /// <summary>The orders of <see cref="CutsNotStarted"/> and <see cref="Joined"/>, which the ones asked for replace.
    /// </summary>
    public ImmutableArray<WorkOrderId> GivenUp { get; } =
    [
        .. NotStarted(network, CutsOf(nodes.Keys)).Concat(JoinedBy(network, orders, shape, rules, pieces))
            .Select(network.WorkOrderOf).OfType<WorkOrderId>(),
    ];

    /// <summary>The parts of a cut section from its start to its end. Its vertices go to them by walking its axis, as the
    /// plan read them (AxisWalk); its ends are those of the axis, even where it passes by them again.</summary>
    public IReadOnlyList<CutPart> PartsOf(RoadSectionId id)
    {
        var section = network.Section(id);
        var axis = network.Axis(id);
        long AlongOf(PlannedNode node) => AxisWalk.AlongOf(axis, node.Position);
        var added = nodes.Where(node => node.Key.Kind == RoadStopKind.OnSection && node.Key.EntityId == id.Value)
            .Select(node => node.Value)
            .OrderBy(AlongOf)
            .ThenBy(node => node.Id);
        PlannedNode[] along = [EndOf(section.Start), .. added, EndOf(section.End)];
        long[] lengths = [0, .. along[1..^1].Select(AlongOf), long.MaxValue];

        return
        [
            .. Enumerable.Range(0, along.Length - 1).Select(i => new CutPart(
                along[i],
                along[i + 1],
                AxisWalk.Between(axis.Span, along[i].Position, lengths[i], along[i + 1].Position, lengths[i + 1]))),
        ];
    }

    /// <summary>What each part of a cut section whose works have not begun asks for if it cannot be planned again, in the
    /// order of its parts: every level of the order of the whole goes to the part whose axis is closest, the first one in a
    /// tie.</summary>
    public IReadOnlyList<RoadOrderRequest> OfPartsOf(RoadSectionId id)
    {
        var asked = AskedOf(id);
        var parts = PartsOf(id);
        var surfaces = asked.Surface.ToLookup(target => ClosestTo(CentreOf(target.Cell), parts));

        return [.. parts.Select((part, i) =>
        {
            ImmutableArray<JunctionPlatform> platforms =
                [.. new[] { part.From, part.To }.SelectMany(PlatformsAt).Distinct()];

            return new RoadOrderRequest(
                asked.Group, [.. surfaces[i]], platforms,
                NodesOf(part.From, part.To, platforms, asked.Nodes, surfaces[i]), GivenUp);
        })];
    }

    /// <summary>What one of <see cref="Joined"/> asks for if it cannot be planned again: what it had, with the platforms
    /// at its ends.</summary>
    public RoadOrderRequest OfJoined(RoadSectionId id)
    {
        var section = network.Section(id);
        var asked = AskedOf(id);
        var (start, end) = (EndOf(section.Start), EndOf(section.End));
        ImmutableArray<JunctionPlatform> platforms = [.. PlatformsAt(start).Concat(PlatformsAt(end)).Distinct()];

        return new(
            asked.Group, asked.Surface, platforms, NodesOf(start, end, platforms, asked.Nodes, asked.Surface), GivenUp);
    }

    public RoadOrderRequest Of(PlannedPiece piece, RoadGroupId group)
    {
        ImmutableArray<RoadNodeCells> joined =
        [
            .. piece.Nodes.Where(stop => stop.Kind == RoadStopKind.ExistingNode)
                .Select(stop => RoadTerraformingRequest.JoinedNodeCells(
                    network, NearestCellsOf(EndOf(new(stop.EntityId))), shape, piece.Surface)),
        ];

        return new(
            group, piece.Surface.Strip, piece.Surface.Platforms,
            NodesOf(
                nodes[piece.From.Identity], nodes[piece.To.Identity], piece.Surface.Platforms, joined, piece.Surface.Strip),
            GivenUp);
    }

    // The ends and the other nodes under the platforms, which every piece, part and road that reaches them lays; and those
    // of the order it had whose cells it still takes, for the platform of another junction close by.
    private ImmutableArray<RoadNodeCells> NodesOf(
        PlannedNode from, PlannedNode to, ImmutableArray<JunctionPlatform> platforms, ImmutableArray<RoadNodeCells> known,
        IEnumerable<TargetCell> surface)
    {
        var others = Known.Where(node => PlatformsAt(node).Any(platforms.Contains));
        PlannedNode[] joined = [.. new[] { from, to }.Concat(others).Distinct()];
        var taken = surface.Select(target => target.Cell).ToHashSet();

        return
        [
            .. joined.Select(node => CellsOf(node, known)),
            .. known.Where(old => Array.TrueForAll(joined, node => node.Id != old.NodeId) && old.Cells.Any(taken.Contains)),
        ];
    }

    // The ends of the pieces and the nodes under their platforms, by ascending id. One that no piece ends at is of the
    // network.
    private PlannedNode[] UnderOf() =>
    [
        .. pieces.SelectMany(piece => piece.Nodes)
            .Select(NodeOf)
            .OfType<PlannedNode>()
            .Distinct()
            .OrderBy(node => node.Id),
    ];

    private PlannedNode? NodeOf(RoadStop stop) => nodes.TryGetValue(stop.Identity, out var node) ? node
        : stop.Kind == RoadStopKind.ExistingNode ? EndOf(new(stop.EntityId))
        : null;

    private static RoadSectionId[] CutsOf(IEnumerable<(RoadStopKind Kind, long EntityId, Mm2 Position)> stops) =>
    [
        .. stops.Where(stop => stop.Kind == RoadStopKind.OnSection)
            .Select(stop => new RoadSectionId(stop.EntityId))
            .Distinct()
            .Order(),
    ];

    private static IEnumerable<RoadSectionId> NotStarted(RoadNetwork network, IEnumerable<RoadSectionId> cuts) =>
        cuts.Where(id => network.Section(id).Condition.State == RoadSectionState.ConfirmedNotStarted);

    private static IReadOnlyList<RoadSectionId> JoinedBy(
        RoadNetwork network, IRoadWorkOrderReader orders, GridShape shape, IRoadRulesReader rules, IReadOnlyList<PlannedPiece> pieces)
    {
        var cuts = CutsOf(pieces.SelectMany(piece => new[] { piece.From.Identity, piece.To.Identity }));

        return
        [
            .. RoadTerraformingRequest.JunctionsJoinedBy(pieces, network, shape, rules)
                .SelectMany(node => RoadTerraformingRequest.AbleToAskAgainAt(network, orders, rules, node))
                .Select(road => road.Id)
                .Where(id => !cuts.Contains(id))
                .Distinct()
                .Order(),
        ];
    }

    private PlannedNode EndOf(RoadNodeId id) => new(id.Value, network.Node(id).Position);

    // A section without an order leaves the ground as it is; its parts may still have a platform to lay.
    private RoadOrderRequest AskedOf(RoadSectionId id)
    {
        var section = network.Section(id);
        if (network.WorkOrderOf(id) is not { } order)
        {
            return new(new(section.Road.Value), [], [], []);
        }

        var strip = RoadPlanSurface.StripCells(shape, network.Axis(id), section.WidthMm).ToHashSet();
        var asked = orders.AskedOf(order, strip);

        // The platform it had where the plan lays another one goes with its order.
        var laidAgain = asked.Nodes.Where(old => Known.Any(node => node.Id == old.NodeId)).SelectMany(old => old.Cells)
            .ToHashSet();

        return asked with
        {
            Surface = [.. asked.Surface.Where(target => strip.Contains(target.Cell) || !laidAgain.Contains(target.Cell))],
        };
    }

    private static int ClosestTo(Mm2 centre, IReadOnlyList<CutPart> parts) => Enumerable.Range(0, parts.Count)
        .MinBy(i => RoadPlanTopology.ClosestOn(parts[i].Axis, centre).SquaredDistanceMm2);

    private Mm2 CentreOf(CellIndex cell)
    {
        const int Half = GridResolve.CellSizeMm / 2;
        var at = shape.CellAt(cell);

        return new((at.X * GridResolve.CellSizeMm) + Half, (at.Z * GridResolve.CellSizeMm) + Half);
    }

    // Those known already are kept: a part has the nodes its order had, with the cells of the platform it already reached.
    private RoadNodeCells CellsOf(PlannedNode node, ImmutableArray<RoadNodeCells> known)
    {
        var cells = known.Where(old => old.NodeId == node.Id).Append(NearestCellsOf(node)).First();
        var cut = CutAt(node) is { } id ? new RoadGroupId(network.Section(id).Road.Value) : default;

        return RoadTerraformingRequest.WithPlatforms(cells, PlatformsAt(node)) with { CutGroup = cut };
    }

    private RoadNodeCells NearestCellsOf(PlannedNode node) =>
        RoadTerraformingRequest.NodeCells(shape, rules.MaxRoadWidthMm / 2, node.Id, node.Position);

    private RoadSectionId? CutAt(PlannedNode node) => nodes
        .Where(stop => stop.Value == node && stop.Key.Kind == RoadStopKind.OnSection)
        .Select(stop => (RoadSectionId?)new RoadSectionId(stop.Key.EntityId))
        .FirstOrDefault(cut => CutsNotStarted.Contains(cut!.Value));

    // The platform the pieces of the plan already lay at one of its nodes.
    private IEnumerable<JunctionPlatform> PlatformsAt(PlannedNode node) => pieces
        .Where(piece => piece.Nodes.Any(stop => NodeOf(stop) == node))
        .SelectMany(piece => piece.Surface.Platforms)
        .Where(platform => RoadTerraformingRequest.Holds(platform, NearestCellsOf(node)))
        .Distinct();
}

// What each section of a plan asks of terraforming, the same for its price and for its orders.
internal sealed partial class RoadPlanChecks
{
    // The cells whose surface the sections already priced; only an order of sections tells which comes first.
    private readonly HashSet<CellIndex> _priced = [];

    public IEnumerable<PlannedPiece> PiecesOf(int section)
    {
        var topology = _topology[section];
        var lengths = TerrainFollowingProfile.LengthsOf(topology.Axis.AsSpan());
        var heightAt = _elevation.HeightsAlong(section, _plan.Sections[section], topology);
        var levelAt = LevelAt(section);
        var platforms = _junctions.PlatformsOverNodesOf(section);
        for (var stop = 0; stop + 1 < topology.Stops.Length; stop++)
        {
            var axis = Piece(section, stop);
            if (_reused[section][stop] is not null || axis.Length < 2)
            {
                continue;
            }

            var source = new StripSource(topology.Axis.AsMemory(), [axis], _plan.Sections[section].WidthMm);
            // A footbridge leaves the ground as it is, so it asks for no order.
            ImmutableArray<TargetCell> strip = IsFootbridge(section)
                ? []
                : RoadPlanSurface.Strip(_shape, source, levelAt);
            var decks = DecksOf(section, stop);
            strip = RoadPlanSurface.Bearing(_shape, strip, decks);
            var cells = strip.Select(cell => cell.Cell).ToHashSet();
            var reached = platforms.Where(over => over.Platform.Cells.Any(cells.Contains)).ToList();

            var piece = new PlannedPiece(
                topology.Stops[stop],
                topology.Stops[stop + 1],
                axis,
                heightAt(lengths[topology.StopVertices[stop]]),
                heightAt(lengths[topology.StopVertices[stop + 1]]),
                new(strip, [.. reached.Select(over => over.Platform)]),
                source.BuiltLengthMm * source.WidthMm,
                [.. reached.SelectMany(over => over.Nodes)]);

            yield return UnderTheDecks(section, piece, decks);
        }
    }

    // The decks a piece leaves in a ramp: those at its ends that are ends of a road that follows the terrain.
    private DeckEnd[] DecksOf(int section, int stop)
    {
        var (planned, stops) = (_plan.Sections[section], _topology[section].Stops);
        if (planned.IsDeck || planned.ProfileMode != RoadProfileMode.FollowTerrain)
        {
            return [];
        }

        return [.. new[] { stop, stop + 1 }.Where(i => i == 0 || i == stops.Length - 1)
            .SelectMany(i => _elevation.DecksAt(stops[i]))];
    }

    // The bank of the earth that bears a deck falls less steeply over its first cell than the steepest deck: where it
    // would pass the deck, its cell is laid at the height of the deck. The cell laid has a bank of its own, so it is
    // asked again; every turn lays or lowers at least one cell under a deck, which ends it. A platform prevails over
    // the strip, so what it leaves over a deck is asked only once.
    private PlannedPiece UnderTheDecks(int section, PlannedPiece piece, DeckEnd[] decks)
    {
        var falling = decks.Where(deck => deck.IsFalling).ToArray();
        while (falling.Length > 0 && OverTheDecks(section, piece, falling) is { Count: > 0 } caps)
        {
            var laid = caps.Select(cap => cap.Cell).ToHashSet();
            ImmutableArray<TargetCell> strip =
            [
                .. piece.Surface.Strip.Where(cell => !laid.Contains(cell.Cell))
                    .Concat(caps.GroupBy(cap => cap.Cell).Select(same => same.MinBy(cap => cap.Target.Units)))
                    .OrderBy(cell => cell.Cell.Value),
            ];
            piece = piece with { Surface = piece.Surface with { Strip = strip } };
        }

        return piece;
    }

    // The cells the earthworks of a piece would leave over a deck and its strip does not hold down, at the height they
    // have to take.
    private List<TargetCell> OverTheDecks(int section, PlannedPiece piece, DeckEnd[] decks)
    {
        var laid = piece.Surface.Strip.ToDictionary(cell => cell.Cell, cell => cell.Target.Units);
        var earthworks = _earthworks.Evaluate(
            _asked.GroupOf(section), piece.Surface.Strip.AsSpan(), piece.Surface.Platforms, SharedNodesOf(piece));

        return
        [
            .. earthworks.Segments.SelectMany(segment => segment.Cells)
                .SelectMany(cell => decks.Where(deck => deck.IsOver(CentreOf(cell.Cell)))
                    .Select(deck => new TargetCell(cell.Cell, new Elevation(deck.HeightBeside(CentreOf(cell.Cell)))))
                    .Where(cap => cell.Target.Units > cap.Target.Units
                        && !(laid.TryGetValue(cap.Cell, out var held) && held <= cap.Target.Units))),
        ];
    }

    private Mm2 CentreOf(CellIndex cell)
    {
        const int Half = GridResolve.CellSizeMm / 2;
        var at = _shape.CellAt(cell);

        return new((at.X * GridResolve.CellSizeMm) + Half, (at.Z * GridResolve.CellSizeMm) + Half);
    }

    /// <summary>The price of a section, or why terraforming cannot do one of its pieces. Asked in the order of
    /// the sections: the surface of a cell an earlier piece prices is not priced again (TD-493).</summary>
    /// <remarks>The preparing of stockpiles forecast is part of the work, and is given apart as well.</remarks>
    public (ReasonCode Rejection, Duration Work, Duration StockpilePreparation) WorkOf(int section, IWorldReaders world)
    {
        var work = default(Duration);
        var preparation = default(Duration);
        var perM2 = _rules.SurfaceWorkPerM2[_plan.Sections[section].TypeId];
        var cells = new HashSet<CellIndex>();
        foreach (var piece in PiecesOf(section).Where(piece => !piece.Surface.Strip.IsEmpty))
        {
            var earthworks = world.Earthworks.Evaluate(
                _asked.GroupOf(section), piece.Surface.Strip.AsSpan(), piece.Surface.Platforms, SharedNodesOf(piece));
            var (rejection, pieceWork, piecePreparation) = RoadPlanSurface.WorkOf(
                earthworks, UnpricedAreaOf(piece, _plan.Sections[section].WidthMm, cells), perM2);
            // A section with no price leaves its cells to the next one.
            if (rejection != ReasonCode.None)
            {
                return (rejection, default, default);
            }

            work += pieceWork;
            preparation += piecePreparation;
        }

        _priced.UnionWith(cells);
        return (ReasonCode.None, work, preparation);
    }

    // Its area less that of the cells under its width that the pieces before it noted as theirs.
    private long UnpricedAreaOf(PlannedPiece piece, int widthMm, HashSet<CellIndex> cells)
    {
        const long CellAreaMm2 = (long)GridResolve.CellSizeMm * GridResolve.CellSizeMm;
        var shared = RoadPlanSurface.CellsUnder(_shape, piece.Axis, widthMm)
            .Count(cell => _priced.Contains(cell) || !cells.Add(cell));

        return Math.Max(0, piece.AreaMm2 - (shared * CellAreaMm2));
    }

    // Of the nodes the plan adds, only those on a road whose works have not begun have an order that shares them: the
    // ends of the piece and any other whose platform it lays, for cuts close to each other are one junction.
    private ImmutableArray<RoadNodeCells> SharedNodesOf(PlannedPiece piece)
    {
        var platforms = piece.Surface.Platforms;
        var existing = piece.Nodes.Where(stop => stop.Kind == RoadStopKind.ExistingNode)
            .Select(stop => RoadTerraformingRequest.JoinedNodeCells(
                _roads, NodeCellsOf(stop, stop.EntityId), _shape, piece.Surface));
        var cuts = _builtNewStops.Where(stop => stop.Kind == RoadStopKind.OnSection)
            .Select(stop => (Node: NodeCellsOf(stop, 0), Road: _roads.Section(new(stop.EntityId))))
            .Where(cut => cut.Road.Condition.State == RoadSectionState.ConfirmedNotStarted
                && platforms.Any(platform => RoadTerraformingRequest.Holds(platform, cut.Node)))
            .Select(cut => RoadTerraformingRequest.WithPlatforms(cut.Node, platforms) with { CutGroup = new(cut.Road.Road.Value) });

        return [.. existing, .. cuts];
    }

    private RoadNodeCells NodeCellsOf(RoadStop stop, long id) =>
        RoadTerraformingRequest.NodeCells(_shape, _rules.MaxRoadWidthMm / 2, id, PositionOf(stop));
}
