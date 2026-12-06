using System;
using System.Linq;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// Names the stage of an age and its work capacity (ciclo-de-vida, rules 5 and 6). The stage is a label
/// computed from the age, never stored.
/// </summary>
public sealed class LifeStageResolver
{
    private readonly LifecycleDefinition _definition;
    private readonly IDeclineAges _declineAges;

    public LifeStageResolver(LifecycleDefinition definition, IDeclineAges declineAges)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(declineAges);
        _definition = definition;
        _declineAges = declineAges;
    }

    public LifeStageId StageAt(Ratio ageYears)
    {
        if (ageYears < _definition.ChildhoodEndAgeYears)
        {
            return LifeStageId.Childhood;
        }

        if (ageYears < _definition.AdolescenceEndAgeYears)
        {
            return LifeStageId.Adolescence;
        }

        if (ageYears < _declineAges.DeclineStartAgeYears)
        {
            return LifeStageId.Adulthood;
        }

        return ageYears < _declineAges.StrongDeclineAgeYears ? LifeStageId.Maturity : LifeStageId.OldAge;
    }

    public Ratio WorkCapacityAt(Ratio ageYears)
    {
        var stage = StageAt(ageYears);
        return _definition.Stages.First(candidate => candidate.Id == stage).WorkCapacity;
    }
}
