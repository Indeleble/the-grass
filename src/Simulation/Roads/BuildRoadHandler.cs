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
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules,
    IRoadObstacleReader? obstacles = null)
    : ICommandHandler<BuildRoadCommand>
{
    // Technical value: past every node of the network, for the nodes of a plan that is not applied yet.
    private const long FirstProvisionalNode = 1L << 62;

    // Technical value: past every road, for the one of a plan that is not applied yet.
    private static readonly RoadId ProvisionalRoad = new(1L << 62);

    public CommandResult Validate(in BuildRoadCommand command, in CommandContext context)
    {
        if (!command.Sections.All(section => CanBeJudged(section.TypeId)))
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
            ? WhatTheRoadsAllow(command)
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

        var piers = pieces.ConvertAll(planned => checks.PiersOf(planned.Section));
        var nodes = NodesOf(pieces, (stop, height) => network.AddNode(stop.Position, height).Value);
        var requests = RequestsOf(pieces, nodes);
        var asked = AskedOf(requests, pieces);
        var road = network.AddRoad();
        var built = BuiltBy(command, new(plan, checks, pieces, nodes), requests, [], road);
        var beside = BesideOf(requests, asked, built)!;
        ReplaceOrders(requests, built, beside);
        foreach (var ((section, request), under) in built.Road.Zip(asked).Zip(piers))
        {
            var id = network.AddSection(section);
            network.RememberPiers(id, under.AsSpan());
            Order(id, request with { Group = new(road.Value) });
        }

        return road.Value;
    }

    // Without the rules of the footbridges, one of theirs would be built and saved as a road on the ground.
    private bool CanBeJudged(int typeId) =>
        typeId < rules.Types.Length && (rules.Footbridge is not null || !rules.Types[typeId].IsFootbridge);

    // What the preview cannot see of the roads the plan cuts or joins before their works begin: how far their orders are,
    // and whether those that take their place fit with the new ones.
    private CommandResult WhatTheRoadsAllow(in BuildRoadCommand command)
    {
        var plan = BuildRoads.PlanOf(command);
        var checks = new RoadPlanChecks(plan, Readers(), rules);
        var pieces = PiecesOf(plan, checks);
        var added = new List<RoadNode>();
        var nodes = NodesOf(pieces, (stop, height) =>
        {
            added.Add(new(new(FirstProvisionalNode + added.Count), stop.Position, height));
            return added[^1].Id.Value;
        });
        var requests = RequestsOf(pieces, nodes);
        if (requests.CutsNotStarted.Count + requests.Joined.Count == 0)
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

        var built = BuiltBy(command, new(plan, checks, pieces, nodes), requests, added, ProvisionalRoad);

        return states.All(state => state == WorkOrderState.ConfirmedNotStarted)
            && BesideOf(requests, AskedOf(requests, pieces), built) is not null
            ? new CommandResult(true, ReasonCode.None)
            : Rejected(BuildRoadRejections.NotBuildable);
    }

    // What the parts of the roads cut before their works begin and the roads joined ask for, in that order: what they would
    // if drawn once the new road is there, with the ramps to its platforms, or else what they had asked for. Null if neither
    // fits with what the new road asks for.
    private List<RoadOrderRequest>? BesideOf(
        BuildRequests requests, IReadOnlyList<RoadOrderRequest> asked, BuiltSections built)
    {
        if (requests.CutsNotStarted.Count + requests.Joined.Count == 0)
        {
            return [];
        }

        var asBuilt = new NetworkAsBuilt(network, built);
        List<RoadSection> sections =
            [.. requests.CutsNotStarted.SelectMany(asBuilt.PartsOf), .. requests.Joined.Select(network.Section)];
        if (new RoadSectionsAgain(network, orders, terrain, rules, asBuilt, obstacles).RequestsInPlaceOf(requests.GivenUp, sections)
            is { } again && CanReplace(again))
        {
            return again;
        }

        List<RoadOrderRequest> before =
            [.. requests.CutsNotStarted.SelectMany(requests.OfPartsOf), .. requests.Joined.Select(requests.OfJoined)];

        return CanReplace(before) ? before : null;

        bool CanReplace(IEnumerable<RoadOrderRequest> beside) =>
            orders.CanReplace([.. beside.Concat(asked).Where(AsksForSomething)]);
    }

    private static List<RoadOrderRequest> AskedOf(
        BuildRequests requests, IEnumerable<(int Section, PlannedPiece Piece)> pieces) =>
        [.. pieces.Select(planned => requests.Of(planned.Piece, RoadWorkOrders.PlannedGroup))];

    private BuiltSections BuiltBy(
        in BuildRoadCommand command, PlannedRoad planned, BuildRequests requests, IReadOnlyList<RoadNode> added, RoadId road)
    {
        var sections = new List<RoadSectionDraft>(planned.Pieces.Count);
        foreach (var (section, piece) in planned.Pieces)
        {
            var drawn = command.Sections[section];
            sections.Add(new(
                road, new(planned.Nodes[piece.From.Identity].Id), new(planned.Nodes[piece.To.Identity].Id), drawn.TypeId,
                planned.Checks.WidthOf(section), drawn.PlanMode, planned.Checks.ProfileModeOf(section),
                StrokeOf(planned.Plan.Sections[section].Stroke, piece.Axis)));
        }

        return new(added, requests.Cuts.ToDictionary(id => id, id => DraftsOf(id, requests.PartsOf(id))), sections);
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

    private RoadStateReaders Readers() => new(network, terrain, orders, obstacles);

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

    // All the orders are given up before those that take their place are asked for.
    private void ReplaceOrders(BuildRequests requests, BuiltSections built, IReadOnlyList<RoadOrderRequest> beside)
    {
        foreach (var order in requests.GivenUp)
        {
            orders.Cancel(order);
        }

        var next = 0;
        foreach (var id in requests.Cuts)
        {
            var added = network.Split(id, [.. built.Parts[id]]);
            foreach (var part in requests.CutsNotStarted.Contains(id) ? added : [])
            {
                Order(part, beside[next++]);
            }
        }

        foreach (var id in requests.Joined)
        {
            network.ForgetWorkOrder(id);
            Order(id, beside[next++]);
        }
    }

    // [PREGUNTA: aplicada la recomendada] The parts keep the chords of the axis, not its arcs, so that the
    // road stays exactly where it was.
    private IReadOnlyList<RoadSectionDraft> DraftsOf(RoadSectionId id, IReadOnlyList<CutPart> parts)
    {
        var section = network.Section(id);

        return [.. parts.Select(part => new RoadSectionDraft(
            section.Road, new(part.From.Id), new(part.To.Id), section.TypeId, section.WidthMm, section.PlanMode,
            section.ProfileMode, Chords(part.Axis)))];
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

    private sealed record PlannedRoad(
        RoadPlan Plan,
        RoadPlanChecks Checks,
        List<(int Section, PlannedPiece Piece)> Pieces,
        Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), PlannedNode> Nodes);
}
