using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The roll that decides whether a settler dies of risk on a day.</summary>
public sealed class DailyDeathRoll
{
    public const string PurposeId = "lifecycle.death";

    public DailyDeathRoll(KeyedRandom random, RollPurposeRegistry purposes)
    {
    }

    public bool Dies(SettlerId settler, long day, Ratio chance) => throw new NotImplementedException();

    internal static bool IsFatal(ulong bits, Ratio chance) => throw new NotImplementedException();
}
