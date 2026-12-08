using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The chance that a pair conceives in a day (ciclo-de-vida, F5).</summary>
/// <remarks>
/// Only the sexes and the ages count here. Whether the two are a pair, alive and meet the conditions of rule 15
/// is for whoever rolls.
/// </remarks>
public sealed class ConceptionChance(LifecycleDefinition definition)
{
    private static readonly Ratio Zero = new(0, 1);

    /// <summary>The two of the pair come in any order; only a woman and a man have a chance above zero.</summary>
    public Ratio Daily(
        in SettlerRecord first, in SettlerRecord second, Ratio counter, Ratio naturalDaysOfTheDay)
    {
        if (first.Sex == second.Sex)
        {
            return Zero;
        }

        var firstIsTheWoman = first.Sex == Sex.Female;
        var woman = firstIsTheWoman ? first : second;
        var man = firstIsTheWoman ? second : first;
        var fertility = RatioMath.Multiply(
            FertilityOf(woman, definition.FemaleFertilityByAge, counter),
            FertilityOf(man, definition.MaleFertilityByAge, counter));
        return YearlyRate.DailyChance(
            RatioMath.Multiply(definition.Conception.RatePerYear, fertility), naturalDaysOfTheDay);
    }

    private static Ratio FertilityOf(in SettlerRecord settler, IReadOnlyList<AgePoint> table, Ratio counter) =>
        FertilityTable.At(table, SettlerAge.YearsAt(counter, settler.BirthCounter));
}
