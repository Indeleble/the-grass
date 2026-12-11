using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>Sends the relief and the substrate in sight of the chunks that a step changed (ADR-0010 D3, D4).</summary>
public sealed class TerrainPublisher : IStatePublisher
{
    public TerrainPublisher(ITerrainReader terrain) => ArgumentNullException.ThrowIfNull(terrain);

    public string PublisherId => "world.terrain";

    public void Publish(in PublishContext context, PublicationWriter writer) => throw new NotImplementedException();
}
