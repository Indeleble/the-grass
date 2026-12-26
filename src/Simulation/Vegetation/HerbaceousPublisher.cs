using System;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>Sends the green and the dry grass of the chunks in which either has changed of step.</summary>
public sealed class HerbaceousPublisher : IStatePublisher
{
    public HerbaceousPublisher(HerbaceousLayer grass, TerrainChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(grass);
        ArgumentNullException.ThrowIfNull(changes);
    }

    public string PublisherId => "vegetation.herbaceous";

    public void Publish(in PublishContext context, PublicationWriter writer) => throw new NotImplementedException();
}
