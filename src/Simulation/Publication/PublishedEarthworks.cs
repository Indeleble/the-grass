using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Publication;

public sealed class PublishedWorkOrder
{
    public long Id { get; init; }

    public bool IsUnfinished { get; init; }

    public long RoadGroup { get; init; }

    public ImmutableArray<int> Footprint { get; init; } = [];

    public ImmutableArray<TargetCell> Targets { get; init; } = [];
}

public readonly record struct PublishedStockpile(
    long Id, long Site, ImmutableArray<CellIndex> Cells, bool IsPrepared, bool IsWet, long FreeRoomCm3);

public sealed class PublishedEarthworks : SharedSnapshot, ISurplusForecast
{
    public ImmutableArray<PublishedWorkOrder> Orders { get; init; } = [];

    public ImmutableArray<StandingWall> Walls { get; init; } = [];

    public ImmutableArray<PublishedStockpile> Stockpiles { get; init; } = [];

    public ImmutableArray<ClearingStore> Storages { get; init; } = [];

    internal bool IsOverlapped(CellIndex cell, in RoadSite site) => Orders.Length < 0;

    internal bool IsOfEarlierSegment(CellIndex cell, in RoadSite site) => Orders.Length < 0;

    internal bool IsPlannedByRoad(in RoadSite site, in TargetCell planned) => Orders.Length < 0;

    internal bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site) => Orders.Length < 0;

    public IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint) => Storages.Clear();

    public IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint) =>
        new int[Orders.Length];
}
