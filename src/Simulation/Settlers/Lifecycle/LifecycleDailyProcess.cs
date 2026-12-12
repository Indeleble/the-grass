using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The day of the game that a daily step closes: its number from 1, the natural days elapsed at its end and
/// the natural days it is worth, fewer on a first day that does not start at midnight (ciclo-de-vida, case 15).
/// </summary>
internal readonly record struct ClosingDay(long Number, Ratio Counter, Ratio NaturalDays)
{
    /// <param name="calendar">The calendar of the game.</param>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    public static ClosingDay Of(Calendar calendar, long completedSteps)
    {
        var counter = Time.NaturalDays.At(calendar, completedSteps);

        // Only the first day can be partial, so the counter in whole days, rounded up, numbers the day.
        var days = RatioMath.Divide(counter, calendar.Factor);
        var number = (days.Numerator + days.Denominator - 1) / days.Denominator;
        return new ClosingDay(number, counter, counter < calendar.Factor ? counter : calendar.Factor);
    }
}

/// <summary>
/// <c>lifecycle.daily</c> as the loop runs it: deaths by risk, pairing, conceptions and births, in that order.
/// Whoever is drawn to die is out of the other three (C17); whoever another system is already killing is out of
/// pairing and conceptions, while a birth of hers is sent and rejected (ciclo-de-vida, case 4).
/// </summary>
/// <param name="commands">The sink of the life cycle system, which gets the deaths before the births.</param>
public sealed class LifecycleDailyChain(
    LifecycleDailyProcess deaths,
    PartnerFormation partners,
    ConceptionStep conceptions,
    BirthEmitter births,
    ICommandSink commands) : IStepProcess
{
    public ProcessDescriptor Descriptor => LifecycleDailyProcess.Descriptor;

    public void Run(in StepContext context)
    {
        // The steps finished, not the number of the step: the day and the ages are read from them (TD-232).
        var completedSteps = context.CompletedSteps;
        var dying = deaths.Run(completedSteps, commands);
        partners.Run(completedSteps, dying);
        conceptions.Run(completedSteps, dying);
        births.Run(completedSteps, deaths.Drawn, commands);
    }
}

/// <summary>The deaths by risk, the first part of the daily step (ciclo-de-vida, rule 10).</summary>
public sealed class LifecycleDailyProcess(
    SettlerTable settlers, Calendar calendar, DeathRisk risk, DailyDeathRoll roll)
{
    /// <summary>Work, attributes, life cycle and needs run in that order (TR-ciclo-005).</summary>
    public static ProcessDescriptor Descriptor { get; } =
        new("lifecycle.daily", StepPhase.Daily, Cadence.DayClose, ["attributes.daily"], []);

    /// <summary>Whose death another system has already sent in this step.</summary>
    public Func<SettlerId, bool> IsAlreadyDying { get; init; } = static _ => false;

    /// <summary>Those drawn to die by the last run; only read within the step that ran it.</summary>
    public IReadOnlyList<SettlerId> Drawn { get; private set; } = [];

    /// <summary>
    /// Rolls every living settler and sends <c>lifecycle.die</c> for those who die, in id order.
    /// </summary>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    /// <param name="commands">The sink of the life cycle system.</param>
    /// <returns>
    /// Those drawn to die and those already dying, in id order: alive until phase 1, but out of the day (C17).
    /// </returns>
    public IReadOnlyList<SettlerId> Run(long completedSteps, ICommandSink commands)
    {
        var day = ClosingDay.Of(calendar, completedSteps);
        var drawn = new List<SettlerId>();
        var dying = new List<SettlerId>();

        // Sheets are never removed, so the ids run from 1 to Count and this visits them in id order.
        for (var value = 1; value <= settlers.Count; value++)
        {
            var settler = settlers.Get(new SettlerId(value));
            if (settler.State != LifecycleState.Alive)
            {
                continue;
            }

            // A second death would replace the cause of the first (CA-16).
            if (IsAlreadyDying(settler.Id))
            {
                dying.Add(settler.Id);
            }
            else if (Dies(settler, day))
            {
                commands.Emit(new DieCommand(settler.Id, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
                drawn.Add(settler.Id);
                dying.Add(settler.Id);
            }
        }

        Drawn = drawn;
        return dying;
    }

    private bool Dies(in SettlerRecord settler, in ClosingDay day)
    {
        var age = SettlerAge.YearsAt(day.Counter, settler.BirthCounter);
        return roll.Dies(settler.Id, day.Number, risk.DailyChance(settler.Id, age, day.NaturalDays));
    }
}
