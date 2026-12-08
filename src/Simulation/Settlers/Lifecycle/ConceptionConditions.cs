using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

public sealed class ConceptionConditions(
    PregnancyTable pregnancies, ConceptionRules rules, IHealthInputs needs, IHomeCapacity homes)
{
    public bool AreMet(SettlerId mother, SettlerId father, Ratio counter, IReadOnlyList<SettlerId> drawnToDie) =>
        throw new NotImplementedException($"{pregnancies} {rules} {needs} {homes}");
}
