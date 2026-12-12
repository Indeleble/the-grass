using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

public readonly record struct BedElevationEdit(CellIndex Cell, Elevation Bed);

public readonly record struct WaterWithdrawal(CellIndex Cell, int System, long Requester, int Units);

public readonly record struct WaterTransfer(CellIndex Source, CellIndex Destination, int System, long Requester, int Units);

public readonly record struct WaterDeposit(CellIndex Cell, int Units);

public readonly record struct RegionalRain(int Region, int UnitsPerCell);

public sealed class WaterStepInput
{
    public IReadOnlyList<BedElevationEdit> ElevationEdits { get; init; } = [];

    public IReadOnlyList<WaterWithdrawal> Withdrawals { get; init; } = [];

    public IReadOnlyList<WaterTransfer> Transfers { get; init; } = [];

    public IReadOnlyList<WaterDeposit> Deposits { get; init; } = [];

    public IReadOnlyList<RegionalRain> Rain { get; init; } = [];
}
