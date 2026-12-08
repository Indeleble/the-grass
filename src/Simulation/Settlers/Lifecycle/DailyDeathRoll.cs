using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The roll that decides whether a settler dies of risk on a day (ciclo-de-vida, rule 10 and F3).</summary>
public sealed class DailyDeathRoll
{
    /// <summary>Word A of the key is the settler id, word B the number of the day from 1; C is unused.</summary>
    public const string PurposeId = "lifecycle.death";

    private readonly KeyedRandom _random;
    private readonly RollPurpose _purpose;

    public DailyDeathRoll(KeyedRandom random, RollPurposeRegistry purposes)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(purposes);
        _random = random;
        _purpose = purposes.Get(PurposeId);
    }

    /// <summary>Depends only on the seed and these arguments, never on who was rolled before.</summary>
    public bool Dies(SettlerId settler, long day, Ratio chance) =>
        IsFatal(_random.Bits(new RollKey(_purpose, (ulong)settler.Value, (ulong)day)), chance);

    // In integers, so that a roll equal to the chance never counts as below it (ADR-0005).
    internal static bool IsFatal(ulong bits, Ratio chance) =>
        KeyedRandom.Succeeds(bits, (ulong)chance.Numerator, (ulong)chance.Denominator);
}
