using System;
using System.Collections.Generic;
using System.Linq;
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

    private readonly KeyedRandom _random;
    private readonly RollPurpose _draw;
    private readonly RollPurpose _pick;

    public PartnerRoll(KeyedRandom random, RollPurposeRegistry purposes)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(purposes);
        _random = random;
        _draw = purposes.Get(PurposeId);
        _pick = purposes.Get(PickPurposeId);
    }

    public bool ComesOut(SettlerId settler, long day, Ratio chance) =>
        IsBelow(_random.Bits(KeyOf(_draw, settler, day)), chance);

    /// <summary>Position, in [0, <paramref name="candidates"/>), of the one picked: all weigh the same.</summary>
    public int Pick(SettlerId settler, long day, int candidates) =>
        (int)_random.Below(KeyOf(_pick, settler, day), (ulong)candidates);

    // In integers, so that a roll equal to the chance never counts as below it (ADR-0005).
    internal static bool IsBelow(ulong bits, Ratio chance) =>
        KeyedRandom.Succeeds(bits, (ulong)chance.Numerator, (ulong)chance.Denominator);

    private static RollKey KeyOf(RollPurpose purpose, SettlerId settler, long day) =>
        new(purpose, (ulong)settler.Value, (ulong)day);
}

/// <summary>The pairing part of the daily step (ciclo-de-vida, rule 13 and F4).</summary>
public sealed class PartnerFormation(SettlerTable settlers, Calendar calendar, PairRules rules, PartnerRoll roll)
{
    private static readonly Ratio Zero = new(0, 1);
    private static readonly Ratio One = new(1, 1);

    private readonly PartnerCandidates _partnerCandidates = new(settlers, rules);

    // Reused between draws; it holds nothing from one day to the next, so it is not state.
    private readonly List<SettlerId> _candidates = [];

    /// <summary>
    /// Pairs the settlers whose roll comes out, in id order. It runs after the deaths of the same day.
    /// </summary>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    /// <param name="drawnToDie">Those the day drew to die: they neither roll nor are candidates.</param>
    public void Run(long completedSteps, IReadOnlyList<SettlerId> drawnToDie)
    {
        var day = ClosingDay.Of(calendar, completedSteps);
        var chance = DailyChance(day.NaturalDays);

        // Pairing adds and removes no sheet, so the living ids stay valid during the walk. Whoever is picked
        // gets a partner at once, so they are no longer available when their turn comes.
        foreach (var id in settlers.LivingIds)
        {
            if (!drawnToDie.Contains(id)
                && _partnerCandidates.IsAvailable(settlers.Get(id), day.Counter)
                && roll.ComesOut(id, day.Number, chance))
            {
                PairWithACandidate(id, day, drawnToDie);
            }
        }
    }

    /// <summary>F4: the chance of looking for a partner in a day of that many natural days, at most 1.</summary>
    internal Ratio DailyChance(Ratio naturalDaysOfTheDay)
    {
        // The years that go by from counter 0 to that many days: the length of the day in years.
        var years = SettlerAge.YearsAt(naturalDaysOfTheDay, Zero);
        var chance = RatioMath.Multiply(rules.FormationRatePerYear, years);
        return chance > One ? One : chance;
    }

    private void PairWithACandidate(SettlerId seeker, in ClosingDay day, IReadOnlyList<SettlerId> drawnToDie)
    {
        _partnerCandidates.CollectFor(seeker, day.Counter, _candidates);
        _candidates.RemoveAll(drawnToDie.Contains);
        if (_candidates.Count == 0)
        {
            return;
        }

        var partner = _candidates[roll.Pick(seeker, day.Number, _candidates.Count)];
        settlers.SetPartner(seeker, partner);
        settlers.SetPartner(partner, seeker);
    }
}
