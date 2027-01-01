using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>Steps 7 and 8 of ADR-0029 D3: the processes and the publication.</summary>
internal static class SessionProcesses
{
    /// <param name="completedSteps">The counter of the loop, which only exists once these processes do.</param>
    public static List<IStepProcess> Build(
        SessionBase game, SessionWorldStates states, CommandQueue queue, Func<long> completedSteps) =>
        [
            states.Terrain.ChangeRecorder,
            new ConservationCheck(states.Resources.Sites),
            new AbsentAttributesDaily(),
            new AbsentWorkAssign(),
            NeedsStep(game, states, queue, completedSteps),
            .. DayClose(game, states, queue),
        ];

    public static PublisherRegistry Publishers(
        SessionBase game,
        SessionWorldStates states,
        SessionTerraforming terraforming,
        CommandQueue queue,
        GameStateChannel status,
        IRegistrationOrder order)
    {
        List<IStatePublisher> publishers =
        [
            new PlayerOutcomePublisher(queue),
            new TerrainPublisher(states.Terrain, game.Table<TerraformingParameters>().Get(0).ColumnFillsDepthMax),
            terraforming.Publisher,
            new SettlerPublication(new LifecycleViewSources(
                states.Settlers, states.Pregnancies, states.Inputs.Stages, game.Calendar, states.Lifecycle.NameOf, game.Lifecycle.Cadences)),
        ];
        order.Reorder(publishers);
        var registry = new PublisherRegistry(pools: null, status);
        publishers.ForEach(registry.Register);
        return registry;
    }

    /// <summary>The audit of the sites is optional to them, so leaving it out would turn it off in silence.</summary>
    public static void RequireAudit(IReadOnlyList<IHashableState> states, IReadOnlyList<IStepProcess> processes)
    {
        foreach (var resources in states.OfType<ResourceState>())
        {
            if (!processes.OfType<ConservationCheck>().Any(check => check.Checks(resources.Sites)))
            {
                throw new InvalidOperationException(
                    $"The conservation audit of '{resources.SystemId}' is missing from the processes.");
            }
        }
    }

    /// <returns>The systems a neutral stands for, in ordinal order.</returns>
    public static IReadOnlyList<string> AbsentSystems(SessionPorts ports, IReadOnlyList<IStepProcess> processes)
    {
        var absent = new SortedSet<string>(ports.AbsentSystems, StringComparer.Ordinal);

        // The ports put these two always: their neutrals are processes.
        SetPresence(absent, "attributes", processes.OfType<AbsentAttributesDaily>().Any());
        SetPresence(absent, "work", processes.OfType<AbsentWorkAssign>().Any());

        // Its neutral is not a port: needs has nobody else to tell until alerts exists.
        absent.Add("alerts");
        return [.. absent];
    }

    private static void SetPresence(SortedSet<string> absent, string system, bool isAbsent)
    {
        if (isAbsent)
        {
            absent.Add(system);
        }
        else
        {
            absent.Remove(system);
        }
    }

    private static NeedsStepProcess NeedsStep(
        SessionBase game, SessionWorldStates states, CommandQueue queue, Func<long> completedSteps)
    {
        // Those of data/: a save only keeps thresholds, schedule and workday, which wear and service never read.
        var needs = game.Table<NeedsDefinition>().Get(0);
        var movement = game.Request.Ports.Movement;
        var wear = new NeedsWear(
            needs,
            states.Inputs.Stages,
            new SettlerAges(states.Settlers, game.Calendar, completedSteps),
            game.StepHours);
        var service = new NeedService(
            needs, new FlowScale(game.Calendar.Factor), game.Request.Ports.Supply, game.StepHours);
        var ports = new NeedsStepPorts(
            wear,
            service,
            movement,
            queue.SinkForSystem(SessionCommands.NeedsEmitter),
            AbsentNeedAlerts.Instance);
        return new NeedsStepProcess(needs, states.Settlers, () => states.Needs.Parts, ports);
    }

    // lifecycle.daily and needs.shelter, which reads who the first drew to die.
    private static IStepProcess[] DayClose(SessionBase game, SessionWorldStates states, CommandQueue queue)
    {
        var (settlers, pregnancies, definition) = (states.Settlers, states.Pregnancies, game.Lifecycle);
        var commands = queue.SinkForSystem(SessionCommands.LifecycleEmitter);
        var deaths = new LifecycleDailyProcess(
            settlers,
            game.Calendar,
            new DeathRisk(definition, states.Inputs.Health),
            new DailyDeathRoll(game.Random, game.Purposes))
        {
            IsAlreadyDying = settler => states.Needs.Parts.Death.IsDying(settler),
        };
        var conceptions = new ConceptionStep(
            settlers,
            pregnancies,
            game.Calendar,
            definition,
            new ConceptionConditions(
                pregnancies, definition.Conception, states.Inputs.Health, game.Request.Ports.HomeCapacity),
            new ConceptionRoll(game.Random, game.Purposes));
        var chain = new LifecycleDailyChain(
            deaths,
            new PartnerFormation(settlers, game.Calendar, definition.Pairs, new PartnerRoll(game.Random, game.Purposes)),
            conceptions,
            new BirthEmitter(settlers, pregnancies, game.Calendar),
            commands);
        return [chain, new ShelterProcess(settlers, () => states.Needs.Parts, () => deaths.Drawn)];
    }
}
