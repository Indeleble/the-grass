using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Roads;

/// <summary>Publishes the road network as an immutable object, rebuilt only when the network has changed.</summary>
public sealed class RoadNetworkPublisher : IStatePublisher
{
    public RoadNetworkPublisher(RoadNetwork network) => ArgumentNullException.ThrowIfNull(network);

    public string PublisherId => "roads.network";

    public static PublishedRoadSectionState StateOf(RoadSectionState state) => throw new NotImplementedException();

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
    }
}
