using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

public readonly record struct StockpileId(long Value) : IEntityId<StockpileId>
{
    public static StockpileId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(StockpileId other) => Value.CompareTo(other.Value);

    public static bool operator <(StockpileId left, StockpileId right) => left.CompareTo(right) < 0;

    public static bool operator >(StockpileId left, StockpileId right) => left.CompareTo(right) > 0;

    public static bool operator <=(StockpileId left, StockpileId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(StockpileId left, StockpileId right) => left.CompareTo(right) >= 0;
}

/// <summary>One stockpile as it is read.</summary>
/// <param name="Cells">Ascending.</param>
public readonly record struct Stockpile(
    StockpileId Id, ImmutableArray<CellIndex> Cells, SiteId Site, bool IsPrepared, bool IsWet);

/// <summary>The stockpiles of the colony, as state; what they hold is in resources.</summary>
public sealed class Stockpiles(ResourceSites sites, TerraformingParameters parameters, double visibleMinDepthM)
    : IHashableState
{
    public string SystemId => throw new NotImplementedException(sites.ToString() + parameters + visibleMinDepthM);

    public IReadOnlyList<StockpileId> Ids => throw new NotImplementedException();

    public bool TryGet(StockpileId id, out Stockpile stockpile) => throw new NotImplementedException();

    /// <summary>Everything it holds, set aside or not, in cubic centimetres.</summary>
    public long ContentOf(StockpileId id) => throw new NotImplementedException();

    /// <summary>The work still to be done before it receives anything.</summary>
    public Duration PreparationWorkOf(StockpileId id) => throw new NotImplementedException();

    /// <summary>The cells that have to be closed to walking, ascending.</summary>
    public IReadOnlyList<CellIndex> ClosedCells() => throw new NotImplementedException();

    /// <summary>Says which stockpiles are under water, with the hysteresis of rule 14.</summary>
    public void EvaluateWater(IStockpileWater water) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
