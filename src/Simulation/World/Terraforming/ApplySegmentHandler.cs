using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ApplySegmentCommand"/>: all the cells of the segment or none.</summary>
public sealed class ApplySegmentHandler(ITerrainReader terrain, ITerrainEditor editor, WorkOrders orders)
    : ICommandHandler<ApplySegmentCommand>
{
    public CommandResult Validate(in ApplySegmentCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{terrain}{editor}{orders}");

    public long Apply(in ApplySegmentCommand command, in CommandContext context) =>
        throw new NotImplementedException();
}
