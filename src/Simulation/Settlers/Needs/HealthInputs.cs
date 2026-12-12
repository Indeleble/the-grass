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

/// <summary>The risk of death that health adds, yearly; the health system owns it (N5).</summary>
public interface IExtraDeathRisk
{
    Ratio ExtraYearlyRisk(SettlerId settler);
}

/// <summary>
/// What the life cycle reads for the risk of death (ciclo-de-vida, F2). Deprivation is that of any need with a
/// level, rest included; conditions have none.
/// </summary>
public sealed class HealthInputs(NeedsDefinition needs, INeedLevelSource levels, IEffectiveHealthSource health)
    : IHealthInputs
{
    private readonly NeedStates _states = new(needs);

    public Ratio EffectiveHealth(SettlerId settler) => health.EffectiveHealthOf(settler);

    // No system adds risk in the MVP; health will.
    public Ratio ExtraYearlyRisk(SettlerId settler) => new(0, 1);

    public bool IsInDeprivation(SettlerId settler)
    {
        var current = levels.LevelsOf(settler);
        for (var id = 0; id < needs.Needs.Count; id++)
        {
            if (needs.Needs[id].Kind == NeedKind.Level && _states.StateOf(id, current[id]) >= NeedState.Deprived)
            {
                return true;
            }
        }

        return false;
    }
}
