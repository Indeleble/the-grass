#pragma warning disable CA1822 // Signatures only, for the failing tests.
using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Water;

public readonly record struct ReachDischargeState(long OwedFine, int StepsLeft);

public sealed class ReachDischarge
{
    public ReachDischarge(AquiferReaches reaches, int stepsPerDay)
    {
    }

    public void BeginDay(IReadOnlyList<long> discharge)
    {
    }

    public IReadOnlyList<WaterDeposit> TakeStep() => [];

    public ReachDischargeState StateOf(int reach) => default;

    public void Restore(ReadOnlySpan<ReachDischargeState> states)
    {
    }
}
