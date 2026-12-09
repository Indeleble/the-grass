using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Wear of warmth per step with the cold of the day (necesidades, F4).</summary>
public sealed class WarmthWear(NeedsDefinition needs, IHomeColdSource cold, Ratio stepHours)
{
    /// <returns>The degrees below comfort at the home of the settler; computed once per settler and day.</returns>
    public Ratio ColdOfTheDay(SettlerId settler) =>
        cold.HomeMinimumCelsiusOf(settler) < needs.ComfortTemperatureCelsius ? stepHours : default;

    /// <returns>The warmth after one step; it never goes below 0 and never rises.</returns>
    public Ratio Worn(Ratio level, Ratio coldOfTheDay, bool hasPlace, bool asleep) =>
        stepHours > default(Ratio) && hasPlace && asleep && coldOfTheDay > default(Ratio) ? default : level;
}
