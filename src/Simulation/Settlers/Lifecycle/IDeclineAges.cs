using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The two ages that belong to attributes: where the body starts to decline (maturity) and where it
/// declines hard (old age). The life cycle reads them and never repeats them (ciclo-de-vida, rule 5).
/// </summary>
public interface IDeclineAges
{
    Ratio DeclineStartAgeYears { get; }

    Ratio StrongDeclineAgeYears { get; }
}
