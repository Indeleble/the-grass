using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terraforming;

public sealed class EarthworksPublisher(
    WorkOrders orders, Stockpiles stockpiles, Func<IReadOnlyList<ClearingStore>> storages) : IStatePublisher
{
    private readonly WorkOrders _orders = orders;
    private readonly Stockpiles _stockpiles = stockpiles;
    private readonly Func<IReadOnlyList<ClearingStore>> _storages = storages;

    public string PublisherId => "world.terraforming.earthworks";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Share(new PublishedEarthworks());
    }
}
