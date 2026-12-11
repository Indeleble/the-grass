using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The summary of the colony (ciclo-de-vida, «Requisitos de interfaz»): what is and what happened yesterday,
/// never what is to come.
/// </summary>
public readonly record struct LifecycleSummaryRow(
    int Childhood,
    int Adolescence,
    int Adulthood,
    int Maturity,
    int OldAge,
    int BirthsYesterday,
    int DeathsYesterday,
    int Deceased,
    double MeanAgeAtDeathYears);

/// <summary>Reads the summary from the sheets; it keeps no state of its own that is hashed or saved.</summary>
public sealed class LifecycleSummary
{
    public LifecycleSummary(SettlerTable settlers, Calendar calendar, LifeStageResolver stages)
    {
    }

    public LifecycleSummaryRow At(Ratio counter) => throw new NotImplementedException();
}
