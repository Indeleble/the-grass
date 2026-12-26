using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Applies <see cref="BuildRoadCommand"/>: a new road with one section between each two nodes of the plan that
/// reuses none, the sections it cuts split at its nodes, and the terraforming order of each section that changes the
/// ground. A section cut before its works begin gives up its order, and its parts ask for theirs (roads rule 11); one that
/// ends where the plan makes a junction asks again for its own, with the platform (rule 6).
/// The result value is the id of the road, or zero for a plan that only reuses roads.
/// </summary>
public sealed class BuildRoadHandler(
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<BuildRoadCommand>
{
    // Technical value: past every node of the network, for the nodes of a plan that is not applied yet.
    private const long FirstProvisionalNode = 1L << 62;

    public CommandResult Validate(in BuildRoadCommand command, in CommandContext context)
    {
        if (command.Sections.Any(section => section.TypeId >= rules.Types.Length))
        {
            return Rejected(BuildRoadRejections.UnknownType);
        }

        if (!command.Sections.All(AnchorsStand))
        {
            return Rejected(RejectionReasons.ResultChanged);
        }

        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(rules).Evaluate(BuildRoads.PlanOf(command), Readers(), evaluation);
        if (!command.Fingerprint.Matches(evaluation.Fingerprint()))
        {
            return Rejected(RejectionReasons.ResultChanged);
        }

        return RoadPlanLimits.IsConfirmable(evaluation)
            ? WhatTheRoadsAllow(BuildRoads.PlanOf(command))
            : Rejected(BuildRoadRejections.NotBuildable);
    }

    public long Apply(in BuildRoadCommand command, in CommandContext context)
    {
        var plan = BuildRoads.PlanOf(command);
        var checks = new RoadPlanChecks(plan, Readers(), rules);

        // Worked out whole before the network changes, which the checks read.
        var pieces = PiecesOf(plan, checks);
        if (pieces.Count == 0)
        {
            return 0;
        }

        var nodes = NodesOf(pieces, (stop, height) => network.AddNode(stop.Position, height).Value);
        var requests = RequestsOf(pieces, nodes);
        var asked = pieces.Select(planned => requests.Of(planned.Piece, RoadWorkOrders.PlannedGroup)).ToList();
        var beside = ReplaceOrders(requests);

        var road = network.AddRoad();
        foreach (var ((section, piece), request) in pieces.Zip(asked))
        {
            var drawn = command.Sections[section];
            var (start, end) = (new RoadNodeId(nodes[piece.From.Identity].Id), new RoadNodeId(nodes[piece.To.Identity].Id));
            var id = network.AddSection(new(
                road, start, end, drawn.TypeId, checks.WidthOf(section), drawn.PlanMode, drawn.ProfileMode,
                StrokeOf(plan.Sections[section].Stroke, piece.Axis)));
            Order(id, request with { Group = new(road.Value) });
        }

        new RoadSectionsAgain(network, orders, terrain, rules).LayBeside(orders, beside);
        return road.Value;
    }

    // What the preview cannot see of the roads the plan cuts or joins before their works begin: how far their orders are,
    // and whether those that take their place fit with the new ones.
    private CommandResult WhatTheRoadsAllow(RoadPlan plan)
    {
        var pieces = PiecesOf(plan, new RoadPlanChecks(plan, Readers(), rules));
        var added = 0;
        var requests = RequestsOf(pieces, NodesOf(pieces, (_, _) => FirstProvisionalNode + added++));
        var cuts = requests.CutsNotStarted.ToList();
        if (cuts.Count + requests.Joined.Count == 0)
        {
            return new CommandResult(true, ReasonCode.None);
        }

        // One that began or finished shows in its section at the next step, and with it in the preview; one cancelled or
        // blocked by itself does not.
        var states = requests.GivenUp.Select(StateOf).ToList();
        if (states.Any(state => state is WorkOrderState.Started or WorkOrderState.Finished))
        {
            return Rejected(RejectionReasons.ResultChanged);
        }

        return states.All(state => state == WorkOrderState.ConfirmedNotStarted) && orders.CanReplace(
            [
                .. cuts.SelectMany(requests.OfPartsOf)
                    .Concat(requests.Joined.Select(requests.OfJoined))
                    .Concat(pieces.Select(planned => requests.Of(planned.Piece, RoadWorkOrders.PlannedGroup)))
                    .Where(AsksForSomething),
            ])
            ? new CommandResult(true, ReasonCode.None)
            : Rejected(BuildRoadRejections.NotBuildable);
    }

    private WorkOrderState? StateOf(WorkOrderId order) => orders.TryGetState(order, out var state) ? state : null;

    private static List<(int Section, PlannedPiece Piece)> PiecesOf(RoadPlan plan, RoadPlanChecks checks) =>
        [.. Enumerable.Range(0, plan.Sections.Length)
            .SelectMany(section => checks.PiecesOf(section).Select(piece => (section, piece)))];

    private BuildRequests RequestsOf(
        List<(int Section, PlannedPiece Piece)> pieces,
        Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), PlannedNode> nodes) =>
        new(network, orders, terrain.Shape, rules, [.. pieces.Select(planned => planned.Piece)], nodes);

    private static CommandResult Rejected(ReasonCode reason) => new(false, reason);

    // The original stroke where the piece is all of it, so that its arcs are kept; else its chords.
    private static Stroke StrokeOf(Stroke drawn, ReadOnlyMemory<Mm2> axis) =>
        axis.Span.SequenceEqual(RoadPlanTopology.SampleAxis(drawn)) ? drawn : Chords(axis.Span);

    private static Stroke Chords(ReadOnlySpan<Mm2> axis)
    {
        var points = new StrokePoint[axis.Length];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new(axis[i]);
        }

        return new(points, new Primitive[axis.Length - 1]);
    }

    private RoadStateReaders Readers() => new(network, terrain, orders);

    // An anchored end names something of the network that may have gone since the player saw it.
    private bool AnchorsStand(BuildRoadSection section) =>
        new[] { section.Points[0], section.Points[^1] }.All(point => point.Anchor.Kind switch
        {
            AnchorKind.Node => LiveSections().Any(
                live => live.Start.Value == point.Anchor.EntityId || live.End.Value == point.Anchor.EntityId),
            AnchorKind.Segment => network.SectionIds.Contains(new RoadSectionId(point.Anchor.EntityId))
                && AnchoredRoad.Of(network, point) is not null,
            _ => true,
        });

    private IEnumerable<RoadSection> LiveSections() => network.SectionIds
        .Select(network.Section)
        .Where(section => !RoadSectionTransitions.IsFinal(section.Condition.State));

    // Every stop a piece ends at, by what makes it one node: those of the network and those it adds.
    private Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), PlannedNode> NodesOf(
        IEnumerable<(int Section, PlannedPiece Piece)> pieces, Func<RoadStop, int, long> add)
    {
        var nodes = new Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), PlannedNode>();
        var ends = pieces.SelectMany(planned => new[]
        {
            (Stop: planned.Piece.From, Height: planned.Piece.FromHeightTenthMm),
            (Stop: planned.Piece.To, Height: planned.Piece.ToHeightTenthMm),
        });
        foreach (var (stop, height) in ends)
        {
            if (!nodes.ContainsKey(stop.Identity))
            {
                nodes[stop.Identity] = stop.Kind == RoadStopKind.ExistingNode
                    ? new(stop.EntityId, network.Node(new(stop.EntityId)).Position)
                    : new(add(stop, height), stop.Position);
            }
        }

        return nodes;
    }

    // The orders of the sections not begun are read before any is given up, and all of them are given up before those that
    // take their place are asked for. Returns those that ask for one again.
    private List<RoadSectionId> ReplaceOrders(BuildRequests requests)
    {
        var joined = requests.Joined.Select(id => (Id: id, Request: requests.OfJoined(id))).ToList();
        var asked = requests.CutsNotStarted.ToDictionary(id => id, requests.OfPartsOf);
        foreach (var order in requests.GivenUp)
        {
            orders.Cancel(order);
        }

        // Worked out before the first split, which would end the sections it reads.
        List<RoadSectionId> beside = [.. requests.Joined];
        var cuts = requests.Cuts.Select(id => (Id: id, Parts: requests.PartsOf(id))).ToList();
        foreach (var (id, parts) in cuts)
        {
            var added = Split(id, parts);
            if (asked.TryGetValue(id, out var ofItsParts))
            {
                for (var i = 0; i < added.Count; i++)
                {
                    Order(added[i], ofItsParts[i]);
                }

                beside.AddRange(added);
            }
        }

        foreach (var (id, request) in joined)
        {
            network.ForgetWorkOrder(id);
            Order(id, request);
        }

        return beside;
    }

    // [PREGUNTA: aplicada la recomendada] The parts keep the chords of the axis, not its arcs, so that the
    // road stays exactly where it was.
    private IReadOnlyList<RoadSectionId> Split(RoadSectionId id, IReadOnlyList<CutPart> parts)
    {
        var section = network.Section(id);

        return network.Split(id, [.. parts.Select(part => new RoadSectionDraft(
            section.Road, new(part.From.Id), new(part.To.Id), section.TypeId, section.WidthMm, section.PlanMode,
            section.ProfileMode, Chords(part.Axis)))]);
    }

    // A section that leaves the ground as it is asks for no order.
    private void Order(RoadSectionId id, RoadOrderRequest request)
    {
        if (AsksForSomething(request) && orders.Order(request) is { } order)
        {
            network.RememberWorkOrder(id, order);
        }
    }

    private static bool AsksForSomething(RoadOrderRequest request) =>
        !request.Surface.IsEmpty || !request.Platforms.IsEmpty;
}
