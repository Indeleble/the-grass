using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>A node of the network that goes elsewhere with the sections that end at it.</summary>
internal readonly record struct NodeMove(RoadNodeId Node, Mm2 To);

/// <summary>What a command lays again: the sections, first those of the node that moves, and their pieces.</summary>
internal sealed record PlannedAgain(
    IReadOnlyList<RoadSection> Sections, RoadPlan Plan, RoadStateReaders Readers, List<PlannedPiece> Pieces);

/// <summary>The sections a command takes from the network, and the nodes under a platform with theirs, which were one
/// junction with them.</summary>
internal sealed record LeavingSections(IReadOnlyList<RoadSection> Sections, IReadOnlySet<RoadNodeId> Junctions);

/// <summary>
/// Sections of the network planned once more with the strokes they were drawn with, for a command that changes one of their
/// nodes or the roads there: what the plan reads, its pieces and the orders that take the place of theirs. It only reads; the
/// handler gives its write access to what changes the orders.
/// </summary>
/// <param name="asBuilt">The network a build will leave, to plan over it before it changes.</param>
internal sealed class RoadSectionsAgain(
    RoadNetwork network, IRoadWorkOrderReader orders, ITerrainReader terrain, IRoadRulesReader rules,
    NetworkAsBuilt? asBuilt = null, IRoadObstacleReader? obstacles = null)
{
    private readonly IRoadNetworkReader _seen = asBuilt ?? (IRoadNetworkReader)network;

    /// <summary>The strokes of the sections held to their nodes, but for the one that moves, if any. None if a stroke cannot reach
    /// the new place.</summary>
    public static RoadPlan? PlanOf(IReadOnlyList<RoadSection> sections, NodeMove? move)
    {
        var planned = ImmutableArray.CreateBuilder<RoadPlanSection>(sections.Count);
        foreach (var section in sections)
        {
            var points = section.Stroke.Points.ToArray();
            points[0] = EndOf(points[0], section.Start, move);
            points[^1] = EndOf(points[^1], section.End, move);
            try
            {
                planned.Add(new(
                    new Stroke(points, section.Stroke.Primitives), section.WidthMm, section.TypeId, section.ProfileMode)
                {
                    IsOfTheNetwork = section.Start != move?.Node && section.End != move?.Node,
                });
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        return new(planned.ToImmutable()) { Groups = [.. sections.Select(section => new RoadGroupId(section.Road.Value))] };
    }

    /// <summary>The state without the sections, nor those they were going to replace, which leave the network with them.
    /// </summary>
    public RoadStateReaders ReadersWithout(IReadOnlyList<RoadSection> sections)
    {
        var hidden = sections.Select(section => section.Id).ToHashSet();
        hidden.UnionWith(network.SectionIds
            .Where(id => network.ReplacementOf(id) is { } works && hidden.Contains(works))
            .ToList());

        return new(new NetworkWithout(_seen, hidden), terrain, orders.InPlaceOf(OrdersOf(sections)), obstacles);
    }

    /// <summary>The sections of a node that moves, and after them those not begun of the junctions at their other ends, whose
    /// platforms change with them. Null if the first ones cannot be laid; the others keep their orders if they cannot.
    /// </summary>
    public PlannedAgain? Of(IReadOnlyList<RoadSection> sections, NodeMove move)
    {
        if (Planned(sections, move) is not { } alone)
        {
            return null;
        }

        var known = sections.Select(section => section.Id).ToHashSet();
        var beside = RoadTerraformingRequest.JunctionsJoinedBy(alone.Pieces, network, terrain.Shape, rules)
            .SelectMany(node => RoadTerraformingRequest.AbleToAskAgainAt(network, orders, rules, node))
            .Where(road => !known.Contains(road.Id))
            .DistinctBy(road => road.Id)
            .OrderBy(road => road.Id)
            .ToList();

        return beside.Count == 0 ? alone : Planned([.. sections, .. beside], move) ?? alone;
    }

    /// <summary>The sections a command is about to end. Only before it changes the network, which says no more what was a
    /// junction.</summary>
    public LeavingSections Leaving(IReadOnlyList<RoadSection> sections) => new(
        sections, PlanJunctionSet.JunctionsAt(network, rules, NodesOf(sections)));

    /// <summary>
    /// The sections not begun that lose with those that left a road of their junction, or banks they had left to them, are
    /// laid as if those had never been. One that cannot keeps its order. Only after all of them have ended.
    /// </summary>
    /// <param name="laid">Those laid after that, if any.</param>
    public void LayNeighbours(IRoadWorkOrders works, LeavingSections left, IReadOnlySet<RoadSectionId>? laid = null)
    {
        var (ended, junctions) = left;

        // One that closes makes its own banks; what one that finished dug stays.
        ImmutableArray<WorkOrderId> cancelled = [.. OrdersOf(ended).Where(order => IsIn(order, WorkOrderState.Cancelled))];
        var changed = NeighboursOf(left).Where(road => laid?.Contains(road.Id) != true && CanAskAgain(road))
            .Where(road => junctions.Contains(road.Start) || junctions.Contains(road.End)
                || TakesBackBanks(road, cancelled))
            .ToList();
        if (changed.Count > 0 && !TryLay(works, changed, cancelled))
        {
            changed.ForEach(road => TryLay(works, [road], cancelled));
        }
    }

    /// <summary>What the sections ask for when they are laid again in place of those orders; null if they cannot be.
    /// </summary>
    public List<RoadOrderRequest>? RequestsInPlaceOf(ImmutableArray<WorkOrderId> givenUp, IReadOnlyList<RoadSection> sections) =>
        Planned(sections, null) is { } again
            ? RequestsOf(again, default).ConvertAll(request => request with { GivenUp = givenUp })
            : null;

    private bool TakesBackBanks(RoadSection road, ImmutableArray<WorkOrderId> cancelled) =>
        network.WorkOrderOf(road.Id) is { } order
        && Planned([road], null) is { } again
        && orders.TakesBackBanks(order, RequestsWithout(again, cancelled)[0]);

    private bool TryLay(
        IRoadWorkOrders works, IReadOnlyList<RoadSection> sections, ImmutableArray<WorkOrderId> cancelled)
    {
        if (Planned(sections, null) is not { } again)
        {
            return false;
        }

        var requests = RequestsWithout(again, cancelled);
        if (!orders.CanReplace([.. requests.Where(request => !request.Surface.IsEmpty)]))
        {
            return false;
        }

        for (var i = 0; i < sections.Count; i++)
        {
            AskAgain(works, sections[i].Id, requests[i]);
        }

        return true;
    }

    // Those of sections that stay, which give up their orders and take on what the ones cancelled made.
    private List<RoadOrderRequest> RequestsWithout(PlannedAgain again, ImmutableArray<WorkOrderId> cancelled)
    {
        ImmutableArray<WorkOrderId> givenUp = [.. OrdersOf(again.Sections), .. cancelled];

        return RequestsOf(again, default).ConvertAll(request => request with { GivenUp = givenUp });
    }

    // Those of their roads and those at their nodes and at the ones close to them, by ascending id.
    private IEnumerable<RoadSection> NeighboursOf(LeavingSections left)
    {
        var (ended, junctions) = left;
        var ofTheirRoads = ended.Select(section => section.Road).Distinct()
            .SelectMany(road => network.SectionsOf(road).ToArray())
            .Where(network.HasLiveSection);
        var atTheirNodes = NodesOf(ended).Concat(junctions).SelectMany(node => RoadTerraformingRequest.SectionsEndingAt(network, node))
            .Select(section => section.Id);

        return ofTheirRoads.Concat(atTheirNodes).Distinct().Order().Select(network.Section);
    }

    private static IEnumerable<RoadNodeId> NodesOf(IEnumerable<RoadSection> sections) =>
        sections.SelectMany(section => new[] { section.Start, section.End }).Distinct();

    private bool CanAskAgain(RoadSection road) =>
        RoadTerraformingRequest.AbleToAskAgainAt(network, orders, rules, road.Start).Any(able => able.Id == road.Id);

    private bool IsIn(WorkOrderId order, WorkOrderState state) => orders.TryGetState(order, out var at) && at == state;

    /// <summary>The section gives up its order, if it has one, for what is asked now.</summary>
    public void AskAgain(IRoadWorkOrders works, RoadSectionId id, RoadOrderRequest request)
    {
        if (network.WorkOrderOf(id) is { } old)
        {
            works.Cancel(old);
            network.ForgetWorkOrder(id);
        }

        Ask(works, id, request);
    }

    /// <summary>The order of a section that has none. One that leaves the ground as it is asks for none.</summary>
    public void Ask(IRoadWorkOrders works, RoadSectionId id, RoadOrderRequest request)
    {
        if (!request.Surface.IsEmpty && works.Order(request) is { } order)
        {
            network.RememberWorkOrder(id, order);
        }
    }

    // [PREGUNTA: aplicada la recomendada] One section for each section of the node, between the new node and
    // the other one: a move that would join, reuse or cut another road is not buildable.
    /// <summary>One piece per section, between the same nodes; null if the plan is anything else.</summary>
    private List<PlannedPiece>? PiecesOf(
        RoadPlan plan, RoadStateReaders readers, IReadOnlyList<RoadSection> sections, NodeMove? move)
    {
        var checks = new RoadPlanChecks(plan, readers, rules);
        var pieces = new List<PlannedPiece>(sections.Count);
        for (var i = 0; i < sections.Count; i++)
        {
            var found = checks.PiecesOf(i).ToList();
            if (found.Count != 1 || !IsAt(found[0].From, sections[i].Start, move) || !IsAt(found[0].To, sections[i].End, move))
            {
                return null;
            }

            pieces.Add(found[0]);
        }

        return pieces;
    }

    /// <summary>One per section, each in its road; those of several roads share the nodes they end at or lay a
    /// platform over.</summary>
    /// <param name="moved">The identifier the node that moves has or will have.</param>
    public List<RoadOrderRequest> RequestsOf(PlannedAgain planned, RoadNodeId moved)
    {
        var (sections, _, readers, pieces) = planned;
        var replaced = OrdersOf(sections);

        return [.. sections.Select((section, i) => new RoadOrderRequest(
            new(section.Road.Value),
            pieces[i].Surface.Strip,
            pieces[i].Surface.Platforms,
            [
                .. pieces[i].Nodes.Select(stop => NodeCellsOf(stop, i, pieces, readers, moved)),
                .. DeckBearings.FarEndsOf(pieces[i], readers.Roads, rules, terrain.Shape),
            ],
            replaced))];
    }

    private PlannedAgain? Planned(IReadOnlyList<RoadSection> sections, NodeMove? move)
    {
        if (PlanOf(sections, move) is not { } plan)
        {
            return null;
        }

        var readers = ReadersWithout(sections);

        return PiecesOf(plan, readers, sections, move) is { } pieces ? new(sections, plan, readers, pieces) : null;
    }

    private static StrokePoint EndOf(StrokePoint drawn, RoadNodeId node, NodeMove? move) => node == move?.Node
        ? new(move.Value.To, default, drawn.HeightTenthMm)
        : new(drawn.Position, new Anchor(AnchorKind.Node, node.Value), drawn.HeightTenthMm);

    private static bool IsAt(RoadStop stop, RoadNodeId node, NodeMove? move) => node == move?.Node
        ? stop.Kind == RoadStopKind.NewNode && stop.Position == move.Value.To
        : stop.Kind == RoadStopKind.ExistingNode && stop.EntityId == node.Value;

    private ImmutableArray<WorkOrderId> OrdersOf(IReadOnlyList<RoadSection> sections) =>
    [
        .. sections.Where(section => asBuilt?.IsAdded(section.Id) != true)
            .Select(section => network.WorkOrderOf(section.Id)).OfType<WorkOrderId>(),
    ];

    // The cells of the node with those the piece shares there with the other pieces and with the roads that stay.
    private RoadNodeCells NodeCellsOf(
        RoadStop stop, int piece, List<PlannedPiece> pieces, RoadStateReaders readers, RoadNodeId moved)
    {
        var surface = pieces[piece].Surface;
        var others = pieces.Where((other, i) => i != piece
                && (other.From.Identity == stop.Identity || other.To.Identity == stop.Identity))
            .SelectMany(other => other.Surface.Strip.Select(cell => cell.Cell));
        var node = stop.Kind == RoadStopKind.ExistingNode
            ? RoadTerraformingRequest.JoinedNodeCells(
                readers.Roads, NodeCellsAt(stop.EntityId, _seen.Node(new(stop.EntityId)).Position), terrain.Shape, surface)
            : NodeCellsAt(moved.Value, stop.Position);

        return RoadTerraformingRequest.SharedNodeCells(node, surface, others);
    }

    private RoadNodeCells NodeCellsAt(long id, Mm2 position) =>
        RoadTerraformingRequest.NodeCells(terrain.Shape, rules.MaxRoadWidthMm / 2, id, position);

    /// <summary>The network as the command will leave it for the plan: without the sections being planned again.</summary>
    private sealed class NetworkWithout(IRoadNetworkReader network, HashSet<RoadSectionId> hidden) : IRoadNetworkReader
    {
        public RoadNode Node(RoadNodeId id) => network.Node(id);

        public RoadSection Section(RoadSectionId id) => network.Section(id);

        public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => network.Axis(id);

        public ReadOnlySpan<FootbridgePier> PiersOf(RoadSectionId id) => network.PiersOf(id);

        public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) =>
            [.. network.SectionsNear(min, max).Where(id => !hidden.Contains(id))];
    }
}
