using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The forced sleep of a settler whose rest ran out (necesidades, rule 18).</summary>
public sealed class ExhaustedRest(NeedsDefinition needs) : IHashableState, IDeathEvents
{
    public string SystemId => "settlers.needs.exhausted_rest";

    public SettlerActivity? Override(SettlerId settler, SettlerActivity previous, ReadOnlySpan<Ratio> levels) =>
        throw new NotImplementedException(needs.ToString());

    public bool IsResting(SettlerId settler) => throw new NotImplementedException();

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
