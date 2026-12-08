using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// What a living woman and man who are a pair have to meet, besides the roll, to conceive on a day
/// (ciclo-de-vida, rule 15). Only her needs and her home count, and the place is not reserved.
/// </summary>
public sealed class ConceptionConditions(
    PregnancyTable pregnancies, ConceptionRules rules, IHealthInputs needs, IHomeCapacity homes)
{
    /// <param name="mother">The woman of the pair.</param>
    /// <param name="father">The man of the pair.</param>
    /// <param name="counter">Natural days at the close of the day.</param>
    /// <param name="drawnToDie">Those the day drew to die: neither of the two may be among them.</param>
    public bool AreMet(SettlerId mother, SettlerId father, Ratio counter, IReadOnlyList<SettlerId> drawnToDie) =>
        !pregnancies.IsPregnant(mother)
        && !drawnToDie.Contains(mother)
        && !drawnToDie.Contains(father)
        && HasWaitedSinceHerLastBirth(mother, counter)
        && !needs.IsInDeprivation(mother)
        && homes.FreePlacesAtHome(mother) > 0;

    private bool HasWaitedSinceHerLastBirth(SettlerId mother, Ratio counter) =>
        !pregnancies.TryGetLastBirth(mother, out var birth)
        || SettlerAge.YearsAt(counter, birth) >= rules.PostpartumWaitYears;
}
