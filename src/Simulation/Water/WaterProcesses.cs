using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>What subphase 2a reads to close the input of a step, besides the requests of the other systems.</summary>
/// <param name="Terrain">The effective bed of the edited cells.</param>
/// <param name="TerrainChanges">The cells phase 1 changed, published at its close.</param>
/// <param name="Rain">The storm of the climate.</param>
/// <param name="River">The water the river brings in each step.</param>
/// <param name="Boundary">Where that water enters and where the river leaves the map.</param>
public sealed record WaterInputSources(
    ITerrainReader Terrain,
    TerrainChangeSet TerrainChanges,
    IRainSource Rain,
    RiverInflow River,
    RiverBoundary Boundary);

/// <summary>
/// The withdrawals, transfers and deposits the other systems ask for; subphase 2a closes them into the input of its
/// step, in canonical order whatever the order of arrival (ADR-0002 D3; ADR-0020 D7).
/// </summary>
public sealed class WaterRequests
{
    public void Withdraw(WaterWithdrawal withdrawal) => throw new NotImplementedException();

    public void Transfer(WaterTransfer transfer) => throw new NotImplementedException();

    public void Deposit(WaterDeposit deposit) => throw new NotImplementedException();
}

/// <summary>
/// The three water processes that open phase 2 (ADR-0002 D3): <c>water.inputs</c>, <c>water.step</c> and
/// <c>water.publish</c>, with the state of the water that enters the hash.
/// </summary>
public sealed class WaterProcesses
{
    public WaterProcesses(WaterSimulation water, WaterInputSources sources)
    {
        ArgumentNullException.ThrowIfNull(water);
        ArgumentNullException.ThrowIfNull(sources);
        throw new NotImplementedException();
    }

    public WaterRequests Requests => throw new NotImplementedException();

    public WaterPublication Publication => throw new NotImplementedException();

    /// <summary>The three processes, for the mounting to register.</summary>
    public IReadOnlyList<IStepProcess> All => throw new NotImplementedException();

    /// <summary>The state of the water in the hash (ADR-0002 D11).</summary>
    public IHashableState State => throw new NotImplementedException();
}
