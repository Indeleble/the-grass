using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The level of each need of each settler.</summary>
public sealed class NeedLevels(NeedsDefinition needs) : INeedLevelSource, IHashableState
{
    public string SystemId => "settlers.needs.levels";

    public void Add(SettlerId settler) => _ = needs;

    public Span<Ratio> LevelsOf(SettlerId settler) => new Ratio[needs.Needs.Count];

    ReadOnlySpan<Ratio> INeedLevelSource.LevelsOf(SettlerId settler) => LevelsOf(settler);

    public void WriteState(ICanonicalWriter writer)
    {
    }
}
