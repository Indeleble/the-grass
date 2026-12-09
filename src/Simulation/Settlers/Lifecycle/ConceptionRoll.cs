using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Whether a woman who may conceive does so on a day.</summary>
public sealed class ConceptionRoll
{
    /// <summary>Word A of the key is the id of the mother, word B the number of the day from 1; C is unused.</summary>
    public const string PurposeId = "lifecycle.conception";

    private readonly KeyedRandom _random;
    private readonly RollPurpose _purpose;

    public ConceptionRoll(KeyedRandom random, RollPurposeRegistry purposes)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(purposes);
        _random = random;
        _purpose = purposes.Get(PurposeId);
    }

    public bool Conceives(SettlerId mother, long day, Ratio chance) =>
        PartnerRoll.IsBelow(_random.Bits(new RollKey(_purpose, (ulong)mother.Value, (ulong)day)), chance);
}

/// <summary>The conception part of the daily step (ciclo-de-vida, rule 15 and F5).</summary>
public sealed class ConceptionStep(
    SettlerTable settlers,
    PregnancyTable pregnancies,
    Calendar calendar,
    LifecycleDefinition definition,
    ConceptionConditions conditions,
    ConceptionRoll roll)
{
    private readonly ConceptionChance _chance = new(definition);

    /// <summary>
    /// Starts the pregnancies of the day, walking the pairs by their lower id. It runs after the deaths of the
    /// same day, and says nothing to anybody.
    /// </summary>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    /// <param name="drawnToDie">Those the day drew to die.</param>
    public void Run(long completedSteps, IReadOnlyList<SettlerId> drawnToDie)
    {
        var day = ClosingDay.Of(calendar, completedSteps);

        foreach (var id in settlers.LivingIds)
        {
            var settler = settlers.Get(id);

            // Taken from the lower id so a pair is seen once; a widowed sheet still points at the deceased.
            if (settler.Partner > id && settlers.IsAlive(settler.Partner))
            {
                TryToConceive(settler, settlers.Get(settler.Partner), day, drawnToDie);
            }
        }
    }

    private void TryToConceive(
        in SettlerRecord first, in SettlerRecord second, in ClosingDay day, IReadOnlyList<SettlerId> drawnToDie)
    {
        if (first.Sex == second.Sex)
        {
            return;
        }

        var (mother, father) = first.Sex == Sex.Female ? (first.Id, second.Id) : (second.Id, first.Id);
        if (conditions.AreMet(mother, father, day.Counter, drawnToDie)
            && roll.Conceives(mother, day.Number, _chance.Daily(first, second, day.Counter, day.NaturalDays)))
        {
            var due = RatioMath.Add(day.Counter, definition.Conception.GestationNaturalDays);
            pregnancies.Start(mother, new Pregnancy(father, due));
        }
    }
}
