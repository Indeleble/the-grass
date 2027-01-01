using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Publishes the work orders, standing walls, stockpiles and storages as one immutable object, rebuilt
/// only when something it holds has changed.</summary>
/// <param name="storages">Every pile and warehouse with its cells, by ascending site: their owner is not
/// terraforming.</param>
public sealed class EarthworksPublisher(
    WorkOrders orders, Stockpiles stockpiles, Func<IReadOnlyList<ClearingStore>> storages) : IStatePublisher
{
    private readonly WorkOrders _orders = orders ?? throw new ArgumentNullException(nameof(orders));
    private readonly Stockpiles _stockpiles = stockpiles ?? throw new ArgumentNullException(nameof(stockpiles));
    private readonly Func<IReadOnlyList<ClearingStore>> _storages =
        storages ?? throw new ArgumentNullException(nameof(storages));

    private PublishedEarthworks? _current;
    private long _dugRevision;

    public string PublisherId => "world.terraforming.earthworks";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var stockpileRows = StockpileRows();
        var storageRows = _storages();
        var hasSameExcavations = _current is not null
            && _dugRevision == _orders.DugRevision
            && _orders.StillPublishesExcavations(_current.Excavations);
        if (_current is null || !hasSameExcavations || !IsStillTrue(_current, stockpileRows, storageRows))
        {
            // What has been dug is copied again only when a cut or a fill is finished or an order starts or stops
            // showing its shapes, which may happen anywhere in the list.
            var excavations = hasSameExcavations ? _current!.Excavations : _orders.ExcavationsToPublish();
            _dugRevision = _orders.DugRevision;

            // Publications that still share the previous one keep it alive until the view gives them back.
            _current?.Retire();
            _current = new PublishedEarthworks(
                _orders.OrdersToPublish(),
                [.. StandingWalls.Finished(_orders)],
                [.. stockpileRows],
                [.. storageRows],
                _stockpiles.Capacity.CubicCentimetres)
            {
                Excavations = excavations,
            };
        }

        writer.Share(_current);
    }

    private bool IsStillTrue(
        PublishedEarthworks published,
        List<PublishedStockpile> stockpileRows,
        IReadOnlyList<ClearingStore> storageRows) =>
        _orders.StillPublishes(published.Orders)
        && StandingWalls.Finished(_orders).SequenceEqual(published.Walls)
        && stockpileRows.SequenceEqual(published.Stockpiles)
        && AreTheSame(published.Storages, storageRows);

    // The owner may answer with new arrays every time, so their cells are compared and not their references.
    private static bool AreTheSame(ImmutableArray<ClearingStore> published, IReadOnlyList<ClearingStore> now) =>
        published.Length == now.Count
        && published.Zip(now).All(pair =>
            pair.First.Site == pair.Second.Site && pair.First.Cells.AsSpan().SequenceEqual(pair.Second.Cells.AsSpan()));

    private List<PublishedStockpile> StockpileRows()
    {
        var rows = new List<PublishedStockpile>();
        foreach (var id in _stockpiles.Ids)
        {
            _stockpiles.TryGet(id, out var stockpile);
            rows.Add(new PublishedStockpile(
                id.Value,
                stockpile.Site.Value,
                stockpile.Cells,
                stockpile.IsPrepared,
                stockpile.IsWet,
                _stockpiles.Capacity.CubicCentimetres - _stockpiles.ContentOf(id)));
        }

        return rows;
    }
}
