using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The two rolls of pairing: whether a settler looks for a partner on a day, and whom they pick.</summary>
public sealed class PartnerRoll
{
    /// <summary>Word A of the key is the settler id, word B the number of the day from 1; C is unused.</summary>
    public const string PurposeId = "lifecycle.partner";

    /// <summary>Same key words as <see cref="PurposeId"/>; the settler is the one who picks.</summary>
    public const string PickPurposeId = "lifecycle.partner_pick";

    public PartnerRoll(KeyedRandom random, RollPurposeRegistry purposes) => throw new NotImplementedException();

    public bool ComesOut(SettlerId settler, long day, Ratio chance) => throw new NotImplementedException();

    /// <summary>Position, in [0, <paramref name="candidates"/>), of the one picked: all weigh the same.</summary>
    public int Pick(SettlerId settler, long day, int candidates) => throw new NotImplementedException();

    internal static bool IsBelow(ulong bits, Ratio chance) => throw new NotImplementedException();
}

/// <summary>The pairing part of the daily step (ciclo-de-vida, rule 13 and F4).</summary>
public sealed class PartnerFormation
{
    public PartnerFormation(SettlerTable settlers, Calendar calendar, PairRules rules, PartnerRoll roll) =>
        throw new NotImplementedException();

    /// <summary>
    /// Pairs the settlers whose roll comes out, in id order. It runs after the deaths of the same day.
    /// </summary>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    /// <param name="drawnToDie">Those the day drew to die: they neither roll nor are candidates.</param>
    public void Run(long completedSteps, IReadOnlyList<SettlerId> drawnToDie) => throw new NotImplementedException();

    /// <summary>F4: the chance of looking for a partner in a day of that many natural days, at most 1.</summary>
    internal Ratio DailyChance(Ratio naturalDaysOfTheDay) => throw new NotImplementedException();
}
