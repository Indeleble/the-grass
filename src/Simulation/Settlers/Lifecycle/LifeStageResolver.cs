using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Names the stage of an age and its work capacity (ciclo-de-vida, rules 5 and 6).</summary>
public sealed class LifeStageResolver
{
    public LifeStageResolver(LifecycleDefinition definition, IDeclineAges declineAges) =>
        throw new NotImplementedException();

    public LifeStageId StageAt(Ratio ageYears) => throw new NotImplementedException();

    public Ratio WorkCapacityAt(Ratio ageYears) => throw new NotImplementedException();
}
