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

public sealed class LifecycleDailyChain(
    LifecycleDailyProcess deaths,
    PartnerFormation partners,
    ConceptionStep conceptions,
    BirthEmitter births,
    ICommandSink commands) : IStepProcess
{
    public ProcessDescriptor Descriptor => throw new System.NotImplementedException();

    public void Run(in StepContext context) =>
        throw new System.NotImplementedException($"{deaths} {partners} {conceptions} {births} {commands}");
}

/// <summary>The daily step of the life cycle: for now, the deaths by risk (ciclo-de-vida, rule 10).</summary>
public sealed class LifecycleDailyProcess(
    SettlerTable settlers, Calendar calendar, DeathRisk risk, DailyDeathRoll roll)
{
    /// <summary>Work, attributes, life cycle and needs run in that order (TR-ciclo-005).</summary>
    public static ProcessDescriptor Descriptor { get; } =
        new("lifecycle.daily", StepPhase.Daily, Cadence.DayClose, ["attributes.daily"], []);

    /// <summary>
    /// Rolls every living settler and sends <c>lifecycle.die</c> for those who die, in id order.
    /// </summary>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    /// <param name="commands">The sink of the life cycle system.</param>
    /// <returns>Those drawn to die: still alive until phase 1, but out of the rest of the day (C17).</returns>
    public IReadOnlyList<SettlerId> Run(long completedSteps, ICommandSink commands)
    {
        var day = ClosingDay.Of(calendar, completedSteps);
        var drawn = new List<SettlerId>();

        // Sheets are never removed, so the ids run from 1 to Count and this visits them in id order.
        for (var value = 1; value <= settlers.Count; value++)
        {
            var settler = settlers.Get(new SettlerId(value));
            if (settler.State == LifecycleState.Alive && Dies(settler, day))
            {
                commands.Emit(new DieCommand(settler.Id, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
                drawn.Add(settler.Id);
            }
        }

        return drawn;
    }

    private bool Dies(in SettlerRecord settler, in ClosingDay day)
    {
        var age = SettlerAge.YearsAt(day.Counter, settler.BirthCounter);
        return roll.Dies(settler.Id, day.Number, risk.DailyChance(settler.Id, age, day.NaturalDays));
    }
}
