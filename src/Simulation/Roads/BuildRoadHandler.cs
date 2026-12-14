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
/// Applies <see cref="BuildRoadCommand"/>: a new road with one section between each two nodes of the plan that
/// reuses none, the built sections it cuts split at its nodes, and the terraforming order of each section that
/// changes the ground. The result value is the id of the road, or zero for a plan that only reuses roads.
/// </summary>
public sealed class BuildRoadHandler(
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<BuildRoadCommand>
{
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
            ? new CommandResult(true, ReasonCode.None)
            : Rejected(BuildRoadRejections.NotBuildable);
    }

    public long Apply(in BuildRoadCommand command, in CommandContext context)
    {
        var plan = BuildRoads.PlanOf(command);
        var checks = new RoadPlanChecks(plan, Readers(), rules);

        // Worked out whole before the network changes, which the checks read.
        var pieces = Enumerable.Range(0, plan.Sections.Length)
            .SelectMany(section => checks.PiecesOf(section).Select(piece => (Section: section, Piece: piece)))
            .ToList();
        if (pieces.Count == 0)
        {
            return 0;
        }

        var nodes = AddNodes(pieces.Select(planned => planned.Piece));
        SplitRoads(nodes);

        var road = network.AddRoad();
        foreach (var (section, piece) in pieces)
        {
            var asked = command.Sections[section];
            var (start, end) = (nodes[piece.From.Identity], nodes[piece.To.Identity]);
            var id = network.AddSection(new(
                road, start, end, asked.TypeId, checks.WidthOf(section), asked.PlanMode, asked.ProfileMode,
                StrokeOf(plan.Sections[section].Stroke, piece.Axis)));
            Order(id, road, piece.Surface);
        }

        return road.Value;
    }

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
        new[] { section.Points[0].Anchor, section.Points[^1].Anchor }.All(anchor => anchor.Kind switch
        {
            AnchorKind.Node => LiveSections().Any(
                live => live.Start.Value == anchor.EntityId || live.End.Value == anchor.EntityId),
            AnchorKind.Segment => LiveSections().Any(live => live.Id.Value == anchor.EntityId),
            _ => true,
        });

    private IEnumerable<RoadSection> LiveSections() => network.SectionIds
        .Select(network.Section)
        .Where(section => !RoadSectionTransitions.IsFinal(section.Condition.State));

    // Every stop a piece ends at, by what makes it one node: those of the network and those it adds. Only
    // looked up, except for the cuts, which are sorted.
    private Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), RoadNodeId> AddNodes(
        IEnumerable<PlannedPiece> pieces)
    {
        var nodes = new Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), RoadNodeId>();
        var ends = pieces.SelectMany(piece => new[]
        {
            (Stop: piece.From, Height: piece.FromHeightTenthMm), (Stop: piece.To, Height: piece.ToHeightTenthMm),
        });
        foreach (var (stop, height) in ends)
        {
            if (!nodes.ContainsKey(stop.Identity))
            {
                nodes[stop.Identity] = stop.Kind == RoadStopKind.ExistingNode
                    ? new RoadNodeId(stop.EntityId)
                    : network.AddNode(stop.Position, height);
            }
        }

        return nodes;
    }

    private void SplitRoads(Dictionary<(RoadStopKind Kind, long EntityId, Mm2 Position), RoadNodeId> nodes)
    {
        var cuts = nodes.Where(node => node.Key.Kind == RoadStopKind.OnSection)
            .GroupBy(node => node.Key.EntityId)
            .OrderBy(group => group.Key);
        foreach (var cut in cuts)
        {
            Split(new RoadSectionId(cut.Key), cut.Select(node => node.Value));
        }
    }

    // [PREGUNTA: aplicada la recomendada] The parts keep the chords of the axis, not its arcs, so that the
    // road stays exactly where it was.
    private void Split(RoadSectionId id, IEnumerable<RoadNodeId> added)
    {
        var section = network.Section(id);
        var axis = network.Axis(id);
        long AlongOf(RoadNodeId node) =>
            RoadPlanTopology.ClosestOn(axis, network.Node(node).Position).LengthAlongMm;
        RoadNodeId[] along = [section.Start, .. added.OrderBy(AlongOf).ThenBy(node => node), section.End];

        var parts = new RoadSectionDraft[along.Length - 1];
        for (var i = 0; i < parts.Length; i++)
        {
            var (from, to) = (network.Node(along[i]).Position, network.Node(along[i + 1]).Position);
            var (fromMm, toMm) = (AlongOf(along[i]), AlongOf(along[i + 1]));
            var inner = axis.ToArray().Where(vertex =>
            {
                var at = RoadPlanTopology.ClosestOn(axis, vertex).LengthAlongMm;

                return at > fromMm && at < toMm && vertex != from && vertex != to;
            });
            parts[i] = new(
                section.Road, along[i], along[i + 1], section.TypeId, section.WidthMm, section.PlanMode,
                section.ProfileMode, Chords([from, .. inner, to]));
        }

        network.Split(id, parts);
    }

    // A section that leaves the ground as it is asks for no order.
    private void Order(RoadSectionId id, RoadId road, RoadSectionSurface surface)
    {
        if (surface.Strip.IsEmpty)
        {
            return;
        }

        var section = network.Section(id);
        var group = new RoadGroupId(road.Value);
        ImmutableArray<RoadNodeCells> cells = [NodeCellsOf(section.Start), NodeCellsOf(section.End)];
        var evaluation = orders.Evaluate(group, surface.Strip.AsSpan(), surface.Platforms, cells);
        if (evaluation.IsBuildable && evaluation.Segments.Count == 0)
        {
            return;
        }

        network.RememberWorkOrder(id, orders.Create(group, surface.Strip, surface.Platforms, cells));
    }

    private RoadNodeCells NodeCellsOf(RoadNodeId id) => RoadTerraformingRequest.NodeCells(
        terrain.Shape, rules.MaxRoadWidthMm / 2, id.Value, network.Node(id).Position);
}
