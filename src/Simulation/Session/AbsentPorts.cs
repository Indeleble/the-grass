using System;
using TheGrass.Simulation.Settlers;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;

namespace TheGrass.Simulation.Session;

public sealed class AbsentNeedSources : INeedSources
{
    public static AbsentNeedSources Instance { get; } = new();

    public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) => throw new NotImplementedException();
    public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs) => throw new NotImplementedException();
    public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => throw new NotImplementedException();
    public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs) => throw new NotImplementedException();
}

public sealed class AbsentWaterSource : IWaterSource
{
    public static AbsentWaterSource Instance { get; } = new();

    public void Withdraw(in WaterWithdrawal withdrawal) => throw new NotImplementedException();
    public void Deposit(long cell, long units) => throw new NotImplementedException();
}

public sealed class AbsentHomeCellSource : IHomeCellSource
{
    public static AbsentHomeCellSource Instance { get; } = new();

    public long HomeCellOf(SettlerId settler) => throw new NotImplementedException();
}

public sealed class AbsentNeedReservations : INeedReservations
{
    public static AbsentNeedReservations Instance { get; } = new();

    public void Reserve(in StockReservation reservation) => throw new NotImplementedException();
    public void Release(SettlerId settler) => throw new NotImplementedException();
    public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation) => throw new NotImplementedException();
}

public sealed class AbsentSettlerMovement : ISettlerMovement
{
    public static AbsentSettlerMovement Instance { get; } = new();

    public void HeadTo(SettlerId settler, Destination destination) => throw new NotImplementedException();
    public bool HasArrived(SettlerId settler, Destination destination) => throw new NotImplementedException();
}

public sealed class AbsentHousingPlaces : IHousingPlaces
{
    public static AbsentHousingPlaces Instance { get; } = new();

    public ReadOnlySpan<Dwelling> Dwellings => throw new NotImplementedException();
}

public sealed class AbsentHomeCapacity : IHomeCapacity
{
    public static AbsentHomeCapacity Instance { get; } = new();

    public int FreePlacesAtHome(SettlerId settler) => throw new NotImplementedException();
}
