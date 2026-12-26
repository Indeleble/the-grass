using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Applies <see cref="MoveNodeCommand"/>: a new node and, for each section of the old one, a section that ends
/// at the new node. A finished section is replaced by its new one; one whose works are not over is cancelled, and the
/// order of the new one takes the place of its own.
/// </summary>
public sealed class MoveNodeHandler(
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<MoveNodeCommand>
{
    // Technical value: past every node of the network, for the one of a move that is not applied yet.
    private static readonly RoadNodeId ProvisionalNode = new(1L << 62);

    /// <summary>What the player is shown of the move: one part per section of the node, in id order.</summary>
    public PlanEvaluation Preview(RoadNodeId node, Mm2 to)
    {
        var sections = SectionsAt(node);
        var evaluation = new PlanEvaluation();
        if (PlanOf(sections, node, to) is { } plan)
        {
            new RoadPlanEvaluator(rules).Evaluate(plan, ReadersWithout(sections), evaluation);
        }

        return evaluation;
    }

    public CommandResult Validate(in MoveNodeCommand command, in CommandContext context)
    {
        var sections = SectionsAt(command.Node);
        if (sections.Count == 0)
        {
            return Rejected(EditRoadRejections.NoSuchTarget);
        }

        if (!sections.All(CanPlanAgain))
        {
            return Rejected(EditRoadRejections.NotEditable);
        }

        if (network.Node(command.Node).Position == command.To
            || PlanOf(sections, command.Node, command.To) is not { } plan)
        {
            return Rejected(EditRoadRejections.NotBuildable);
        }

        var evaluation = new PlanEvaluation();
        var readers = ReadersWithout(sections);
        new RoadPlanEvaluator(rules).Evaluate(plan, readers, evaluation);
        if (!command.Fingerprint.Matches(evaluation.Fingerprint()))
        {
            return Rejected(RejectionReasons.ResultChanged);
        }

        return RoadPlanLimits.IsConfirmable(evaluation)
            && PiecesOf(plan, readers, sections, command) is { } pieces
            && orders.CanReplace([.. RequestsOf(sections, pieces, readers, ProvisionalNode, command.To)
                .Where(request => !request.Surface.IsEmpty)])
            ? new CommandResult(true, ReasonCode.None)
            : Rejected(EditRoadRejections.NotBuildable);
    }

    public long Apply(in MoveNodeCommand command, in CommandContext context)
    {
        var sections = SectionsAt(command.Node);
        var plan = PlanOf(sections, command.Node, command.To)!;
        var readers = ReadersWithout(sections);

        // Worked out whole before the network changes, which the checks read.
        var checks = new RoadPlanChecks(plan, readers, rules);
        var pieces = PiecesOf(plan, readers, sections, command)!;

        var first = pieces[0];
        var movesItsStart = sections[0].Start == command.Node;
        var node = network.AddNode(command.To, movesItsStart ? first.FromHeightTenthMm : first.ToHeightTenthMm);
        var requests = RequestsOf(sections, pieces, readers, node, command.To);
        for (var i = 0; i < sections.Count; i++)
        {
            var old = sections[i];
            var (start, end) = old.Start == command.Node ? (node, old.End) : (old.Start, node);
            var id = network.AddSection(new(
                old.Road, start, end, old.TypeId, checks.WidthOf(i), old.PlanMode, old.ProfileMode,
                Unanchored(plan.Sections[i].Stroke)));
            Retire(old, id);

            // A section that leaves the ground as it is asks for no order.
            if (!requests[i].Surface.IsEmpty && orders.Order(requests[i]) is { } order)
            {
                network.RememberWorkOrder(id, order);
            }
        }

        RoadEliminations.MakeBanksAgain(network, orders, sections);
        return node.Value;
    }

    private static CommandResult Rejected(ReasonCode reason) => new(false, reason);

    private static Stroke Unanchored(Stroke stroke) => new(
        [.. stroke.Points.ToArray().Select(point => new StrokePoint(point.Position, default, point.HeightTenthMm))],
        stroke.Primitives);

    private List<RoadSection> SectionsAt(RoadNodeId node) =>
    [
        .. network.SectionIds.Select(network.Section).Where(section =>
            !RoadSectionTransitions.IsFinal(section.Condition.State)
            && (section.Start == node || section.End == node)),
    ];

    private bool CanPlanAgain(RoadSection section) =>
        section.Condition.State is not (RoadSectionState.BeingReplaced or RoadSectionState.Dismantling)
        && RoadEliminations.CanPlanAgain(network, orders, section.Id);

    // The strokes of the sections with the node elsewhere, held to their other node. None if a stroke cannot
    // reach the new place.
    private static RoadPlan? PlanOf(List<RoadSection> sections, RoadNodeId node, Mm2 to)
    {
        var planned = ImmutableArray.CreateBuilder<RoadPlanSection>(sections.Count);
        foreach (var section in sections)
        {
            var points = section.Stroke.Points.ToArray();
            var (moved, held, far) = section.Start == node
                ? (0, points.Length - 1, section.End)
                : (points.Length - 1, 0, section.Start);
            points[moved] = new(to, default, points[moved].HeightTenthMm);
            points[held] = new(points[held].Position, new Anchor(AnchorKind.Node, far.Value), points[held].HeightTenthMm);
            try
            {
                planned.Add(new(
                    new Stroke(points, section.Stroke.Primitives), section.WidthMm, section.TypeId,
                    section.ProfileMode));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        return new(planned.ToImmutable()) { Groups = [.. sections.Select(section => new RoadGroupId(section.Road.Value))] };
    }

    // Nor the sections they were going to replace, which leave the network with them.
    private RoadStateReaders ReadersWithout(List<RoadSection> sections)
    {
        var hidden = sections.Select(section => section.Id).ToHashSet();
        hidden.UnionWith(network.SectionIds
            .Where(id => network.ReplacementOf(id) is { } works && hidden.Contains(works))
            .ToList());

        return new(new NetworkWithout(network, hidden), terrain, orders.InPlaceOf(OrdersOf(sections)));
    }

    // [PREGUNTA: aplicada la recomendada] One section for each section of the node, between the new node and
    // the other one: a move that would join, reuse or cut another road is not buildable.
    private List<PlannedPiece>? PiecesOf(
        RoadPlan plan, IWorldReaders readers, List<RoadSection> sections, in MoveNodeCommand command)
    {
        var checks = new RoadPlanChecks(plan, readers, rules);
        var pieces = new List<PlannedPiece>(sections.Count);
        for (var i = 0; i < sections.Count; i++)
        {
            var found = checks.PiecesOf(i).ToList();
            var movesItsStart = sections[i].Start == command.Node;
            if (found.Count != 1 || !Joins(found[0], sections[i], movesItsStart, command.To))
            {
                return null;
            }

            pieces.Add(found[0]);
        }

        return pieces;
    }

    private static bool Joins(PlannedPiece piece, RoadSection section, bool movesItsStart, Mm2 to)
    {
        var (moved, held) = movesItsStart ? (piece.From, piece.To) : (piece.To, piece.From);
        var far = movesItsStart ? section.End : section.Start;

        return moved.Kind == RoadStopKind.NewNode && moved.Position == to
            && held.Kind == RoadStopKind.ExistingNode && held.EntityId == far.Value;
    }

    private void Retire(RoadSection old, RoadSectionId replacement)
    {
        if (old.Condition.State is RoadSectionState.Built or RoadSectionState.Cut)
        {
            network.Replace(old.Id, replacement);
            return;
        }

        // Handed over first: cancelling would give back the sections it was going to replace.
        network.HandOverReplacements(old.Id, replacement);
        RoadEliminations.End(network, orders, old.Id);
    }

    private ImmutableArray<WorkOrderId> OrdersOf(List<RoadSection> sections) =>
        [.. sections.Select(section => network.WorkOrderOf(section.Id)).OfType<WorkOrderId>()];

    // One per section, each in its road; those of several roads share the new node as they shared the old one.
    private List<RoadOrderRequest> RequestsOf(
        List<RoadSection> sections, List<PlannedPiece> pieces, RoadStateReaders readers, RoadNodeId moved, Mm2 to)
    {
        var replaced = OrdersOf(sections);

        return [.. sections.Select((section, i) =>
        {
            var surface = pieces[i].Surface;
            var others = pieces.Where((_, other) => other != i)
                .SelectMany(piece => piece.Surface.Strip.Select(cell => cell.Cell));
            var held = pieces[i].From.Kind == RoadStopKind.ExistingNode ? pieces[i].From : pieces[i].To;

            return new RoadOrderRequest(
                new(section.Road.Value),
                surface.Strip,
                surface.Platforms,
                [
                    RoadTerraformingRequest.SharedNodeCells(NodeCellsAt(moved.Value, to), surface, others),
                    RoadTerraformingRequest.JoinedNodeCells(
                        readers.Roads,
                        NodeCellsAt(held.EntityId, network.Node(new(held.EntityId)).Position),
                        terrain.Shape,
                        surface),
                ],
                replaced);
        })];
    }

    private RoadNodeCells NodeCellsAt(long id, Mm2 position) =>
        RoadTerraformingRequest.NodeCells(terrain.Shape, rules.MaxRoadWidthMm / 2, id, position);

    /// <summary>The network as the move will leave it for the plan: without the sections being planned again.
    /// </summary>
    private sealed class NetworkWithout(RoadNetwork network, HashSet<RoadSectionId> hidden) : IRoadNetworkReader
    {
        public RoadNode Node(RoadNodeId id) => network.Node(id);

        public RoadSection Section(RoadSectionId id) => network.Section(id);

        public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => network.Axis(id);

        public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) =>
            [.. network.SectionsNear(min, max).Where(id => !hidden.Contains(id))];
    }
}

/// <summary>Applies <see cref="SplitSectionCommand"/>: the section ends as split and its two parts, in the
/// condition it had, share a new node.</summary>
public sealed class SplitSectionHandler(RoadNetwork network, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<SplitSectionCommand>
{
    public CommandResult Validate(in SplitSectionCommand command, in CommandContext context)
    {
        if (!network.HasLiveSection(command.Section))
        {
            return new(false, EditRoadRejections.NoSuchTarget);
        }

        // This command does not ask the parts for orders of their own, as building a road across does, so it takes no
        // section whose works are not over (D78); and nothing joins a footbridge on its deck (rule 9).
        var section = network.Section(command.Section);
        if (section.Condition.State is not (RoadSectionState.Built or RoadSectionState.Cut)
            || section.TypeId == rules.Footbridge?.TypeId)
        {
            return new(false, EditRoadRejections.NotEditable);
        }

        return CanCutAt(command.Section, command.At)
            ? new(true, ReasonCode.None)
            : new(false, EditRoadRejections.NotBuildable);
    }

    public long Apply(in SplitSectionCommand command, in CommandContext context)
    {
        var section = network.Section(command.Section);
        var axis = network.Axis(command.Section);
        var cut = RoadPlanTopology.ClosestOn(axis, command.At);
        var node = network.AddNode(
            cut.Position, HeightAt(command.Section, section, axis, cut.Position, cut.LengthAlongMm));

        // [PREGUNTA: aplicada la recomendada] As when a plan cuts a road, the parts keep the chords of the axis,
        // and its vertices go to them by walking it.
        var span = axis.Span;
        network.Split(command.Section,
        [
            PartOf(section, section.Start, node, AxisWalk.Between(span, span[0], 0, cut.Position, cut.LengthAlongMm)),
            PartOf(section, node, section.End, AxisWalk.Between(span, cut.Position, cut.LengthAlongMm, span[^1], long.MaxValue)),
        ]);

        return node.Value;
    }

    private static int HeightAt(RoadSection section, int startHeight, int endHeight, long along, long length) =>
        Exact.ToGrid(startHeight + Exact.Rounded((Int128)((long)endHeight - startHeight) * along, length));

    private static RoadSectionDraft PartOf(RoadSection section, RoadNodeId start, RoadNodeId end, Mm2[] axis)
    {
        var stroke = new Stroke(
            [.. axis.Select(vertex => new StrokePoint(vertex))], new Primitive[axis.Length - 1]);

        return new(section.Road, start, end, section.TypeId, section.WidthMm, section.PlanMode, section.ProfileMode, stroke);
    }

    // Following the terrain, the profile gives the height, as when the section was planned; on a fixed grade, the
    // line between its nodes does.
    private int HeightAt(RoadSectionId id, RoadSection section, ReadOnlyMemory<Mm2> axis, Mm2 at, long along) =>
        RoadPlanElevation.HeightOnSection(network, rules, new GroundSurface(terrain), id, at)
        ?? HeightAt(
            section, network.Node(section.Start).HeightTenthMm, network.Node(section.End).HeightTenthMm,
            along, AxisWalk.LengthOf(axis.Span));

    // On the surface of the road, and leaving both parts as long as two nodes must be apart.
    private bool CanCutAt(RoadSectionId id, Mm2 at)
    {
        var section = network.Section(id);
        var cut = RoadPlanTopology.ClosestOn(network.Axis(id), at);
        var spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;

        return 4 * cut.SquaredDistanceMm2 <= (long)section.WidthMm * section.WidthMm
            && new[] { section.Start, section.End }.All(end =>
                RoadPlanTopology.SquaredDistance(cut.Position, network.Node(end).Position) >= spacingSquared);
    }
}

/// <summary>Applies <see cref="DeleteSegmentCommand"/>. Those that shared banks with the section make them.</summary>
public sealed class DeleteSegmentHandler(RoadNetwork network, IRoadWorkOrders orders, IRoadRulesReader rules)
    : ICommandHandler<DeleteSegmentCommand>
{
    public CommandResult Validate(in DeleteSegmentCommand command, in CommandContext context)
    {
        if (!network.HasLiveSection(command.Section))
        {
            return new(false, EditRoadRejections.NoSuchTarget);
        }

        return RoadEliminations.CanEnd(network, orders, rules, command.Section)
            ? new(true, ReasonCode.None)
            : new(false, EditRoadRejections.NotEditable);
    }

    public long Apply(in DeleteSegmentCommand command, in CommandContext context)
    {
        // With the works that were replacing it, which end too.
        var ended = new[] { command.Section, network.ReplacementOf(command.Section) }.OfType<RoadSectionId>()
            .Select(network.Section)
            .ToList();
        RoadEliminations.End(network, orders, command.Section);
        RoadEliminations.MakeBanksAgain(network, orders, ended);

        return 0;
    }
}

/// <summary>Applies <see cref="DismantleRoadCommand"/>: every section of the road, or none. The other roads make the banks
/// they shared with it.</summary>
public sealed class DismantleRoadHandler(RoadNetwork network, IRoadWorkOrders orders, IRoadRulesReader rules)
    : ICommandHandler<DismantleRoadCommand>
{
    public CommandResult Validate(in DismantleRoadCommand command, in CommandContext context)
    {
        var sections = LiveSectionsOf(command.Road);
        if (sections.Count == 0)
        {
            return new(false, EditRoadRejections.NoSuchTarget);
        }

        return sections.All(id => RoadEliminations.CanEnd(network, orders, rules, id))
            ? new(true, ReasonCode.None)
            : new(false, EditRoadRejections.NotEditable);
    }

    public long Apply(in DismantleRoadCommand command, in CommandContext context)
    {
        var sections = LiveSectionsOf(command.Road);
        foreach (var id in sections)
        {
            // Ending one may already have ended another: the works that were replacing it.
            if (network.HasLiveSection(id))
            {
                RoadEliminations.End(network, orders, id);
            }
        }

        RoadEliminations.MakeBanksAgain(network, orders, [.. sections.Select(network.Section)]);
        return 0;
    }

    private List<RoadSectionId> LiveSectionsOf(RoadId road) =>
        [.. network.SectionsOf(road).ToArray().Where(network.HasLiveSection)];
}

/// <summary>How a section leaves the network by an edit (roads, states and transitions): what is finished is
/// dismantled, what is not is cancelled with its order, and so are the works that were replacing it.</summary>
internal static class RoadEliminations
{
    /// <summary>Whether a section can be replaced, if it is finished, or cancelled, if it is not.</summary>
    public static bool CanPlanAgain(RoadNetwork network, IRoadWorkOrders orders, RoadSectionId id) =>
        network.Section(id).Condition.State switch
        {
            RoadSectionState.Built or RoadSectionState.Cut => true,
            RoadSectionState.BeingReplaced or RoadSectionState.Dismantling => false,
            _ => CanGiveUpOrder(network, orders, id),
        };

    public static bool CanEnd(
        RoadNetwork network, IRoadWorkOrders orders, IRoadRulesReader rules, RoadSectionId id)
    {
        var section = network.Section(id);

        // A finished footbridge is dismantled with works of its own, which do not exist yet.
        var isFootbridge = section.TypeId == rules.Footbridge?.TypeId;

        return section.Condition.State switch
        {
            RoadSectionState.Built or RoadSectionState.Cut => !isFootbridge,
            RoadSectionState.BeingReplaced => !isFootbridge
                && (network.ReplacementOf(id) is not { } works || CanGiveUpOrder(network, orders, works)),
            RoadSectionState.Dismantling => false,
            _ => CanGiveUpOrder(network, orders, id),
        };
    }

    /// <summary>Only after <see cref="CanEnd"/>.</summary>
    public static void End(RoadNetwork network, IRoadWorkOrders orders, RoadSectionId id)
    {
        switch (network.Section(id).Condition.State)
        {
            case RoadSectionState.BeingReplaced:
                if (network.ReplacementOf(id) is { } works)
                {
                    Cancel(network, orders, works);
                }

                network.Transition(id, RoadSectionState.Dismantled);
                break;
            case RoadSectionState.Built or RoadSectionState.Cut:
                network.Transition(id, RoadSectionState.Dismantled);
                break;
            default:
                Cancel(network, orders, id);
                break;
        }
    }

    /// <summary>The sections that share a road or a node with those that ended make the banks they had left to them, if
    /// their works have not begun. Only after all of them have ended.</summary>
    public static void MakeBanksAgain(RoadNetwork network, IRoadWorkOrders orders, IReadOnlyList<RoadSection> ended)
    {
        ImmutableArray<WorkOrderId> cancelled = [.. ended.Select(section => network.WorkOrderOf(section.Id)).OfType<WorkOrderId>()];
        var ofTheirRoads = ended.Select(section => section.Road).Distinct()
            .SelectMany(road => network.SectionsOf(road).ToArray())
            .Where(network.HasLiveSection);
        var atTheirNodes = ended.SelectMany(section => new[] { section.Start, section.End }).Distinct()
            .SelectMany(node => RoadTerraformingRequest.SectionsEndingAt(network, node))
            .Select(section => section.Id);
        foreach (var id in ofTheirRoads.Concat(atTheirNodes).Distinct().Order())
        {
            if (network.WorkOrderOf(id) is { } order && orders.MakeBanksAgain(order, cancelled, StripOf(network, id)) is { } again)
            {
                network.RememberWorkOrder(id, again);
            }
        }
    }

    private static Func<GridShape, IReadOnlyCollection<CellIndex>> StripOf(RoadNetwork network, RoadSectionId id) =>
        shape => [.. RoadPlanSurface.StripCells(shape, network.Axis(id), network.Section(id).WidthMm)];

    private static void Cancel(RoadNetwork network, IRoadWorkOrders orders, RoadSectionId id)
    {
        if (network.WorkOrderOf(id) is { } order && orders.CanCancel(order))
        {
            orders.Cancel(order);
        }

        network.Transition(id, RoadSectionState.Cancelled);
    }

    // An order that is over stays as it is; one that is neither over nor cancellable is blocked.
    private static bool CanGiveUpOrder(RoadNetwork network, IRoadWorkOrders orders, RoadSectionId id) =>
        network.WorkOrderOf(id) is not { } order
        || orders.CanCancel(order)
        || (orders.TryGetState(order, out var state) && state is WorkOrderState.Finished or WorkOrderState.Cancelled);
}
