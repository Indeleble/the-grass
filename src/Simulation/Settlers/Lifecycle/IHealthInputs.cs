using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// What the risk of death reads from other systems: attributes (effective health), health (the extra risk)
/// and needs (deprivation at the close of the day). None of them has its own epic yet (ciclo-de-vida, F2).
/// </summary>
public interface IHealthInputs
{
    /// <summary>Effective health of the settler, from 1 to 100, with the decline of its age.</summary>
    Ratio EffectiveHealth(SettlerId settler);

    /// <summary>Extra yearly risk added to the table risk; zero in the MVP.</summary>
    Ratio ExtraYearlyRisk(SettlerId settler);

    /// <summary>True if any need with a level is in deprivation or exhausted at the close of the day.</summary>
    bool IsInDeprivation(SettlerId settler);
}
