using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The state of a cell of water, as hydrology publishes it.</summary>
public enum WaterState
{
    Dry,
    Wet,
    Flooded,
}

/// <summary>A place a need can be served from: a storage with stock or a cell of water.</summary>
/// <param name="Id">The storage or the cell.</param>
/// <param name="Point">Where a burn happens.</param>
/// <param name="Free">Free stock of the resource, scaled by k; unused for water.</param>
/// <param name="Fuel">Index of its fuel in <see cref="FuelRules.Fuels"/>; unused otherwise.</param>
/// <param name="Water">Unused for a storage.</param>
public readonly record struct SupplyPoint(
    long Id, Mm2 Point = default, Ratio Free = default, int Fuel = 0, WaterState Water = WaterState.Dry);

/// <summary>Where a path starts: the settler, or the building it eats at.</summary>
public readonly record struct CostOrigin(SettlerId Settler, long? Building = null);

/// <summary>What the choice of a source reads from stocks, water, zones and transport.</summary>
public interface INeedSources
{
    /// <summary>
    /// By ascending id, from the index of free stock of the resource of the need, or of visible water, in the
    /// connected zone of the settler: never a walk over every storage or cell (ADR-0028 D5).
    /// </summary>
    ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId);

    /// <returns>False when there is no path.</returns>
    bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs);

    /// <summary>
    /// The workers' buildings, or the camp, of the zone of its post, by ascending id; empty when there are none.
    /// </summary>
    ReadOnlySpan<long> MealPlacesOf(SettlerId settler);

    /// <returns>False when there is no path from the post to the building.</returns>
    bool TryGetCostFromPost(SettlerId settler, long building, out long costMs);
}

/// <summary>A settler's hold on the stock of a storage; amounts are scaled by k.</summary>
public readonly record struct StockReservation(SettlerId Settler, int NeedId, long SourceId, Ratio Amount);

/// <summary>
/// The reservations of the owner of the stock (ADR-0015 D3). Requests are commands, applied in phase 1 of the next
/// step; the consumption of a service takes what was reserved.
/// </summary>
public interface INeedReservations
{
    void Reserve(in StockReservation reservation);

    /// <summary>Releases whatever the settler holds or has asked for; harmless with nothing to release.</summary>
    void Release(SettlerId settler);

    bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation);
}

/// <summary>A settler that goes to serve a need.</summary>
/// <param name="Level">The level of the need, which also ranks the settler for scarce stock.</param>
/// <param name="Fresh">Newly decided; otherwise it is already on its way and keeps its place if it can.</param>
/// <param name="WarmthPending">What the night fire still has to pay.</param>
/// <param name="MealAtWork">The meal of the workday, eaten by the post (rule 12).</param>
public readonly record struct SourceClaim(
    SettlerId Settler, int NeedId, Ratio Level, bool Fresh, Ratio WarmthPending = default, bool MealAtWork = false);

/// <summary>Where transport takes a settler that goes to a source.</summary>
/// <param name="MealPlace">The building it eats at, with food taken from the source; null to go to the source.</param>
public readonly record struct PlacedSource(int NeedId, long SourceId, long? MealPlace);

/// <summary>The sources a settler can serve its needs from.</summary>
public interface IReachableSources
{
    bool HasReachableSource(SettlerId settler, int needId);

    /// <summary>Fixes where the settler goes and files its request for stock.</summary>
    /// <returns>Whether the place it goes to is a different one.</returns>
    bool Claim(in SourceClaim claim);

    /// <summary>Whether the source can be used once there: stock is only used when it has been granted.</summary>
    bool CanServe(SettlerId settler, int needId);

    /// <summary>Which fuel the settler burns for the need, and where.</summary>
    BurnSite SiteOf(SettlerId settler, int needId);

    /// <summary>The consumption of a service has been sent.</summary>
    void Served(SettlerId settler, int needId);

    /// <summary>The settler gives up a service it was walking to.</summary>
    void Abandon(SettlerId settler);
}
