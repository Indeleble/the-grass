using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Wear of the levels of needs per step (necesidades, F1).</summary>
public sealed class NeedsWear(
    NeedsDefinition needs, LifeStageResolver stages, ISettlerAgeSource ages, Ratio stepHours)
{
    public Ratio Worn(int needId, Ratio level, SettlerId settler, bool asleep)
    {
        _ = (needs, stages, ages, stepHours, needId, level, settler, asleep);
        throw new NotImplementedException();
    }
}
