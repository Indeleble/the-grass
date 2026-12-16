using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>Applies <see cref="MoveNodeCommand"/>.</summary>
public sealed class MoveNodeHandler(
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<MoveNodeCommand>
{
    public PlanEvaluation Preview(RoadNodeId node, Mm2 to) => throw new NotImplementedException();

    public CommandResult Validate(in MoveNodeCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{network} {orders} {terrain} {rules}");

    public long Apply(in MoveNodeCommand command, in CommandContext context) => throw new NotImplementedException();
}

/// <summary>Applies <see cref="SplitSectionCommand"/>.</summary>
public sealed class SplitSectionHandler(RoadNetwork network, IRoadRulesReader rules)
    : ICommandHandler<SplitSectionCommand>
{
    public CommandResult Validate(in SplitSectionCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{network} {rules}");

    public long Apply(in SplitSectionCommand command, in CommandContext context) => throw new NotImplementedException();
}

/// <summary>Applies <see cref="DeleteSegmentCommand"/>.</summary>
public sealed class DeleteSegmentHandler(RoadNetwork network, IRoadWorkOrders orders, IRoadRulesReader rules)
    : ICommandHandler<DeleteSegmentCommand>
{
    public CommandResult Validate(in DeleteSegmentCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{network} {orders} {rules}");

    public long Apply(in DeleteSegmentCommand command, in CommandContext context) => throw new NotImplementedException();
}

/// <summary>Applies <see cref="DismantleRoadCommand"/>.</summary>
public sealed class DismantleRoadHandler(RoadNetwork network, IRoadWorkOrders orders, IRoadRulesReader rules)
    : ICommandHandler<DismantleRoadCommand>
{
    public CommandResult Validate(in DismantleRoadCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{network} {orders} {rules}");

    public long Apply(in DismantleRoadCommand command, in CommandContext context) => throw new NotImplementedException();
}
