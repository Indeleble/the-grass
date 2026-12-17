#pragma warning disable CA1822 // Signatures only, for the failing tests.
using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Water;

public readonly record struct WellRequest(long Id, int Reach, long TenthsOfLitre);

public readonly record struct WellSupply(long Id, long TenthsOfLitre);

public sealed class Aquifer
{
    public Aquifer(HydrologyAquiferParameters parameters, Ratio naturalDaysPerDay, IReadOnlyList<int> cellsPerReach)
    {
    }

    public long VolumeOf(int reach) => 0;

    public long CapacityOf(int reach) => 0;

    public long RoomOf(int reach) => 0;

    public void Restore(ReadOnlySpan<long> volumes)
    {
    }

    public IReadOnlyList<long> CloseDay(ReadOnlySpan<long> percolation) => [];

    public IReadOnlyList<long> CloseSettlingDay() => [];

    public IReadOnlyList<WellSupply> ServeWells(IReadOnlyList<WellRequest> requests) => [];
}
