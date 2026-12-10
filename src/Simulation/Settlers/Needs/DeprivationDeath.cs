using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Counts the steps a settler spends exhausted and sends the death by privation (necesidades, rule 19).</summary>
public sealed class DeprivationDeath : IHashableState, IDeathEvents
{
    public DeprivationDeath(NeedsDefinition needs, Ratio stepHours)
    {
    }

    public string SystemId => "settlers.needs.exhaustion";

    public void Run(SettlerId settler, ReadOnlySpan<Ratio> levels, ICommandSink commands) =>
        throw new NotImplementedException();

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
