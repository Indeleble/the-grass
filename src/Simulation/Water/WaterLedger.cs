using System.Collections.Generic;

namespace TheGrass.Simulation.Water;

/// <summary>How a return of water to the soil of a cell splits between the soil and the sheet.</summary>
public readonly record struct SoilReturn(long ToSoilUnits, long ToSheetUnits);

public sealed class WaterLedger
{
    private long _stub;

    public WaterLedger(IReadOnlyList<string> systemIds)
    {
    }

    public static SoilReturn SplitSoilReturn(long soilUnits, long soilCapacityUnits, long returnedUnits) => default;

    public long BalanceOf(int system) => _stub;

    public long Grant(int system, long requestedUnits) => _stub;

    internal void Await(IReadOnlyList<WaterWithdrawal> withdrawals) => _stub = 0;

    internal void Settle(IReadOnlyList<int> served) => _stub = 0;
}
