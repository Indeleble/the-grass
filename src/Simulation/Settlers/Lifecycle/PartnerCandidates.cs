using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The settlers one settler may pair with (ciclo-de-vida, rule 13).</summary>
public sealed class PartnerCandidates(SettlerTable settlers, PairRules rules)
{
    public void CollectFor(SettlerId seeker, Ratio counter, List<SettlerId> candidates) =>
        throw new NotImplementedException($"{settlers.SystemId} {rules}");
}
