using System;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>How much a service takes from the world.</summary>
public sealed record ServiceAmounts(NeedService Service, FuelBurning Fuel, FlowScale Scale);

/// <summary>
/// The source each settler goes to for a need: the one with the cheapest path, then the lowest id (necesidades,
/// rule 12). Food and fuel are reserved on the way (rule 29); water is not (rule 13). Choosing costs one path
/// cost per candidate of the index, and a settler that holds its reservation costs none.
/// </summary>
public sealed class SourceSelection(
    NeedsDefinition needs, ServiceAmounts amounts, INeedSources sources, INeedReservations stock)
    : IReachableSources, IDrinkers, IHashableState, IDeathEvents, INeedShortfalls
{
    private const long NoBuilding = -1;

    // One row per settler that is going, or went, to a source.
    private readonly ChildTable<SettlerId, Choice> _choices = new();

    private readonly ReservationPlanner _planner = new();

    // The settlers whose drink hydrology has not answered yet (rule 13, deferred balance); the row says nothing else.
    private readonly ChildTable<SettlerId, bool> _awaitingWater = new();

    public string SystemId => "settlers.needs.sources";

    public bool HasReachableSource(SettlerId settler, int needId)
    {
        // Its level has not risen yet: asking again would draw the same water twice.
        if (IsAwaitingWater(settler, needId))
        {
            return false;
        }

        if (UsesStock(needId) && stock.TryGetReserved(settler, needId, out _))
        {
            return true;
        }

        var origin = new CostOrigin(settler);
        foreach (ref readonly var candidate in sources.CandidatesFor(settler, needId))
        {
            if (IsAvailable(needId, candidate) && sources.TryGetCost(origin, needId, candidate.Id, out _))
            {
                return true;
            }
        }

        return false;
    }

    // A drink that has not been answered had a source, whatever HasReachableSource says meanwhile.
    public bool LacksSource(SettlerId settler, int needId) =>
        !IsAwaitingWater(settler, needId) && !HasReachableSource(settler, needId);

    public bool Claim(in SourceClaim claim)
    {
        var held = TryGetChoice(claim.Settler, claim.NeedId, out var previous);
        var keeps = UsesStock(claim.NeedId)
            ? stock.TryGetReserved(claim.Settler, claim.NeedId, out _)
            : held && !claim.Fresh && IsStillVisible(claim.Settler, previous);
        if (keeps || !TryChoose(claim, out var source, out var building))
        {
            return false;
        }

        if (UsesStock(claim.NeedId))
        {
            Wish(claim, source);
        }

        Store(claim.Settler, new Choice(claim.NeedId, source.Id, building, source.Fuel, source.Point));
        return !held || source.Id != previous.SourceId || building != previous.Building;
    }

    public bool CanServe(SettlerId settler, int needId) => UsesStock(needId)
        ? stock.TryGetReserved(settler, needId, out _)
        : TryGetChoice(settler, needId, out _);

    public BurnSite SiteOf(SettlerId settler, int needId) => TryGetChoice(settler, needId, out var choice)
        ? new BurnSite(settler, needs.Burning.Fuels[choice.Fuel], choice.Point)
        : throw new InvalidOperationException($"Settler {settler.Value} has no source for need {needId}.");

    public void Served(SettlerId settler, int needId)
    {
        if (!UsesStock(needId) && _awaitingWater.RowsOf(settler).IsEmpty)
        {
            _awaitingWater.Insert(settler, 0, true);
        }
    }

    /// <summary>Hydrology has answered what the settler drank, even if nothing.</summary>
    public void WaterAnswered(SettlerId settler) => _awaitingWater.RemoveParent(settler);

    public void Abandon(SettlerId settler)
    {
        var rows = _choices.RowsOf(settler);
        if (rows.IsEmpty)
        {
            return;
        }

        if (stock.TryGetReserved(settler, rows[0].NeedId, out _))
        {
            stock.Release(settler);
        }

        _choices.RemoveParent(settler);
    }

    /// <summary>Where transport takes the settler; null when it has no source.</summary>
    public PlacedSource? PlaceOf(SettlerId settler)
    {
        var rows = _choices.RowsOf(settler);
        return rows.IsEmpty
            ? null
            : new PlacedSource(
                rows[0].NeedId, rows[0].SourceId, rows[0].Building == NoBuilding ? null : rows[0].Building);
    }

    /// <summary>Once per step, after every settler has decided: the order of need is across settlers.</summary>
    public void SendReservations() => _planner.SendTo(stock);

    public void SettlerDied(SettlerId settler)
    {
        _awaitingWater.RemoveParent(settler);
        var rows = _choices.RowsOf(settler);
        if (rows.IsEmpty)
        {
            return;
        }

        // Unlike a settler that gives up, one may die before its request has been applied, so it is released
        // without asking whether it was granted.
        if (UsesStock(rows[0].NeedId))
        {
            stock.Release(settler);
        }

        _choices.RemoveParent(settler);
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _choices);
        foreach (var choice in _choices.Rows)
        {
            writer.Write(choice.NeedId);
            writer.Write(choice.SourceId);
            writer.Write(choice.Building);
            writer.Write(choice.Fuel);
            writer.Write(choice.Point.X);
            writer.Write(choice.Point.Z);
        }

        TableExport.WriteRows(writer, _awaitingWater);
    }

    internal void Import(ICanonicalReader reader, SavedIdMap savedNeeds, SavedIdMap savedFuels)
    {
        SettlerRows.Read(reader, _choices, from => ReadChoice(from, savedNeeds, savedFuels));
        SettlerRows.Read(reader, _awaitingWater, static _ => true);
    }

    private Choice ReadChoice(ICanonicalReader reader, SavedIdMap savedNeeds, SavedIdMap savedFuels)
    {
        var need = savedNeeds[reader.ReadInt32()];
        var source = reader.ReadInt64();
        var building = reader.ReadInt64();
        var fuel = reader.ReadInt32();

        // Only a need served by burning names a fuel; any other keeps the 0 it was written with.
        if (UsesStock(need) && needs.Needs[need].PointsPerUnit.Numerator == 0)
        {
            fuel = savedFuels[fuel];
        }

        return new Choice(need, source, building, fuel, new Mm2(reader.ReadInt32(), reader.ReadInt32()));
    }

    private bool UsesStock(int needId) => needs.Needs[needId].Source.Kind != NeedSourceKind.Water;

    private bool IsAwaitingWater(SettlerId settler, int needId) =>
        !UsesStock(needId) && !_awaitingWater.RowsOf(settler).IsEmpty;

    private bool IsAvailable(int needId, in SupplyPoint candidate) =>
        UsesStock(needId) ? candidate.Free.Numerator > 0 : candidate.Water != WaterState.Dry;

    private bool IsStillVisible(SettlerId settler, in Choice choice)
    {
        foreach (ref readonly var candidate in sources.CandidatesFor(settler, choice.NeedId))
        {
            if (candidate.Id == choice.SourceId)
            {
                return candidate.Water != WaterState.Dry;
            }
        }

        return false;
    }

    // Rule 12: the meal of the workday takes the food nearest to the building by the post; without a building,
    // or food it can reach, the nearest to the settler.
    private bool TryChoose(in SourceClaim claim, out SupplyPoint source, out long building)
    {
        if (claim.MealAtWork
            && TryNearestMealPlace(claim.Settler, out building)
            && TryCheapest(new CostOrigin(claim.Settler, building), claim.NeedId, out source))
        {
            return true;
        }

        building = NoBuilding;
        return TryCheapest(new CostOrigin(claim.Settler), claim.NeedId, out source);
    }

    // The candidates come by ascending id, so a strictly cheaper cost keeps the lowest id of a tie (ADR-0015 D8).
    private bool TryCheapest(in CostOrigin origin, int needId, out SupplyPoint best)
    {
        var found = false;
        var cheapest = 0L;
        best = default;
        foreach (ref readonly var candidate in sources.CandidatesFor(origin.Settler, needId))
        {
            if (IsAvailable(needId, candidate)
                && sources.TryGetCost(origin, needId, candidate.Id, out var cost)
                && (!found || cost < cheapest))
            {
                (found, cheapest, best) = (true, cost, candidate);
            }
        }

        return found;
    }

    private bool TryNearestMealPlace(SettlerId settler, out long best)
    {
        var found = false;
        var cheapest = 0L;
        best = NoBuilding;
        foreach (var place in sources.MealPlacesOf(settler))
        {
            if (sources.TryGetCostFromPost(settler, place, out var cost) && (!found || cost < cheapest))
            {
                (found, cheapest, best) = (true, cost, place);
            }
        }

        return found;
    }

    private void Wish(in SourceClaim claim, in SupplyPoint source)
    {
        var natural = needs.Needs[claim.NeedId].PointsPerUnit.Numerator > 0
            ? amounts.Service.NaturalAmount(claim.NeedId, claim.Level)
            : amounts.Fuel.NaturalAmount(
                needs.Burning.Fuels[source.Fuel], new WarmthStatus(claim.Level, claim.WarmthPending));
        if (natural.Numerator > 0)
        {
            var wanted = new StockReservation(
                claim.Settler, claim.NeedId, source.Id, amounts.Scale.ToWorldFlow(natural));
            _planner.Add(new ReservationWish(claim.Level, wanted, source.Free));
        }
    }

    private bool TryGetChoice(SettlerId settler, int needId, out Choice choice)
    {
        var rows = _choices.RowsOf(settler);
        choice = rows.IsEmpty ? default : rows[0];
        return !rows.IsEmpty && choice.NeedId == needId;
    }

    private void Store(SettlerId settler, Choice choice)
    {
        var rows = _choices.RowsOf(settler);
        if (rows.IsEmpty)
        {
            _choices.Insert(settler, 0, choice);
        }
        else
        {
            rows[0] = choice;
        }
    }

    private readonly record struct Choice(int NeedId, long SourceId, long Building, int Fuel, Mm2 Point);
}
