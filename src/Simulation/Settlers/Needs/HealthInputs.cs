using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Where the levels of the needs of a settler are read, by need id.</summary>
public interface INeedLevelSource
{
    ReadOnlySpan<Ratio> LevelsOf(SettlerId settler);
}

/// <summary>Where the effective health of a settler is read; attributes own it.</summary>
public interface IEffectiveHealthSource
{
    Ratio EffectiveHealthOf(SettlerId settler);
}

/// <summary>What the life cycle reads for the risk of death (ciclo-de-vida, F2).</summary>
public sealed class HealthInputs(NeedsDefinition needs, INeedLevelSource levels, IEffectiveHealthSource health)
    : IHealthInputs
{
    private readonly (NeedsDefinition, INeedLevelSource, IEffectiveHealthSource) _skeleton = (needs, levels, health);

    public Ratio EffectiveHealth(SettlerId settler) => throw new NotImplementedException(_skeleton.ToString());

    public Ratio ExtraYearlyRisk(SettlerId settler) => throw new NotImplementedException();

    public bool IsInDeprivation(SettlerId settler) => throw new NotImplementedException();
}
