using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The pieces of a step of needs that hold no state, and where it sends what it says.</summary>
/// <param name="Movement">The same one the service decision moves the settlers with.</param>
/// <param name="Commands">The sink of the needs system, for the deaths by privation.</param>
public sealed record NeedsStepPorts(
    NeedsWear Wear, NeedService Service, ISettlerMovement Movement, ICommandSink Commands, INeedAlertSink Alerts);

/// <summary>
/// <c>needs.step</c>: one step of needs for every living settler, in id order (necesidades, rule 21). The cold at
/// home and the night fire are not mounted until climate and buildings exist (ADR-0029 D7).
/// </summary>
/// <param name="parts">Read on every step: they are only built when a game starts or is loaded.</param>
public sealed class NeedsStepProcess(
    NeedsDefinition needs, SettlerTable settlers, Func<NeedsParts> parts, NeedsStepPorts ports) : IStepProcess
{
    // Null when a mod has no need that sleeping recovers.
    private readonly int? _restNeed =
        needs.Needs.FirstOrDefault(need => need.Source.Kind == NeedSourceKind.Activity)?.Id;

    public ProcessDescriptor Descriptor { get; } =
        new("needs.step", StepPhase.PerStep, Cadence.EveryStep, ["work.assign"], []);

    public void Run(in StepContext context)
    {
        var game = parts();
        var secondOfDay = context.StartDate.SecondOfDay;

        // With no work system there are no posts: everybody follows the schedule of those without one.
        var day = new SettlerDay(game.Workdays.ScheduleFor(null), HasPost: false);
        foreach (var settler in settlers.LivingIds)
        {
            Step(game, settler, secondOfDay, day);
        }

        // Once all have decided: the order of the requests is one across settlers.
        game.Sources.SendReservations();
        game.Water.SendWithdrawals(game.Sources);
        game.Alerts.Publish(ports.Alerts);
    }

    private void Step(NeedsParts game, SettlerId settler, int secondOfDay, in SettlerDay day)
    {
        var levels = game.Levels.LevelsOf(settler);

        // The decision reads the levels the step starts with (rules 10, 11 and 21) and writes none. It goes
        // before the wear because the wear has to know whether the settler sleeps in this step (F1).
        var activity = game.Decision.Run(settler, secondOfDay, day, levels);
        var asleep = activity.Kind == ActivityKind.Sleep && ports.Movement.HasArrived(settler, Destination.Home);
        for (var need = 0; need < levels.Length; need++)
        {
            levels[need] = ports.Wear.Worn(need, levels[need], settler, asleep);
        }

        if (asleep && _restNeed is { } rest)
        {
            levels[rest] = ports.Service.Slept(levels[rest], game.Shelter.HasPlace(settler));
        }

        game.Death.Run(settler, levels, ports.Commands);
        game.Alerts.Observe(settler, levels);
    }
}
