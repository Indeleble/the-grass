using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// Wear of warmth per step with the cold of the day (necesidades, F4). The cold is worked out once per settler
/// and day from the minimum temperature at the home; it does not change during the day.
/// </summary>
/// <param name="needs">The comfort temperature and the wear of warmth, which are data.</param>
/// <param name="cold">Where the minimum temperature of the day at a home is read.</param>
/// <param name="stepHours">The hours of a step of the world (dt_h), exact.</param>
public sealed class WarmthWear(NeedsDefinition needs, IHomeColdSource cold, Ratio stepHours)
{
    private static readonly Ratio Zero = new(0, 1);

    /// <returns>The degrees below comfort at the home of the settler; 0 when there is no cold.</returns>
    public Ratio ColdOfTheDay(SettlerId settler)
    {
        var degrees = RatioMath.Subtract(needs.ComfortTemperatureCelsius, cold.HomeMinimumCelsiusOf(settler));
        return degrees < Zero ? Zero : degrees;
    }

    /// <summary>The warmth after one step. Asleep it does not wear: the night fire is paid before sleeping.</summary>
    /// <returns>The level, never below 0 and never above what it was.</returns>
    public Ratio Worn(Ratio level, Ratio coldOfTheDay, bool hasPlace, bool asleep)
    {
        if (asleep)
        {
            return level;
        }

        var perHour = RatioMath.Multiply(needs.WarmthWearPerDegreeHour, coldOfTheDay);
        var withShelter = hasPlace ? perHour : RatioMath.Multiply(perHour, needs.ShelterlessWarmthFactor);
        var worn = RatioMath.Subtract(level, RatioMath.Multiply(withShelter, stepHours));
        return worn < Zero ? Zero : worn;
    }
}
