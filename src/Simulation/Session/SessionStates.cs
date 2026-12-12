using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>What the states and the processes of settlers are built on.</summary>
internal sealed record SessionBase(
    SessionRequest Request, WorldTimeParameters Time, KeyedRandom Random, RollPurposeRegistry Purposes)
{
    private const int SecondsPerHour = 3_600;

    public Calendar Calendar { get; } = new(Time.WorldStepSeconds, Time.DaysPerSeason, Time.StartSecondOfDay);

    public Ratio StepHours => new(Time.WorldStepSeconds, SecondsPerHour);

    public LifecycleDefinition Lifecycle => Table<LifecycleDefinition>().Get(0);

    public IContentTable<T> Table<T>() => TableOf<T>(Request.Content);

    /// <summary>Tables are looked for by what they hold: their names are those of the bindings of Content.</summary>
    public static IContentTable<T> TableOf<T>(ContentSet content) =>
        content.Tables.Values.OfType<IContentTable<T>>().SingleOrDefault()
            ?? throw new InvalidOperationException($"The content has no table of '{typeof(T).Name}'.");
}

/// <summary>The states of one game, each as it goes into the hash and the save.</summary>
internal sealed record SessionWorldStates(
    SettlerTable Settlers,
    PregnancyTable Pregnancies,
    LifecycleSavableState Lifecycle,
    NeedsSavableState Needs,
    ResourceState Resources,
    GameStateMachine Status,
    TerrainGrid Terrain,
    LifecycleInputs Inputs);

/// <summary>What the life cycle and needs hand to each other.</summary>
internal sealed record LifecycleInputs(LifeStageResolver Stages, IHealthInputs Health);

/// <summary>
/// The health of a world without attributes: that of reference, which leaves the risk of death as it is.
/// </summary>
// [PREGUNTA: aplicada la recomendada — ADR-0029 D7 names no neutral for health; this one is given the reference
// points of the life cycle, so that it moves no risk. It is not an Absent… type, which takes no input]
internal sealed class UnmountedHealth(Ratio referencePoints) : IEffectiveHealthSource
{
    public Ratio EffectiveHealthOf(SettlerId settler) => referencePoints;
}

/// <summary>Steps 4 and 5 of ADR-0029 D3: the states of the world and the events between systems.</summary>
internal static class SessionStates
{
    public static SessionWorldStates Build(SessionBase game, GameStatePublisher status)
    {
        var settlers = new SettlerTable();
        var pregnancies = new PregnancyTable();
        var lifecycle = new LifecycleSavableState(settlers, pregnancies, game.Table<SettlerNames>().Get(0));
        var stages = new LifeStageResolver(game.Lifecycle, AbsentDeclineAges.Instance);
        var needs = new NeedsSavableState(
            new NeedsRules(game.Table<NeedsDefinition>().Get(0), game.Table<ScheduleDefinition>().Get(0)),
            rules => Needs(game, rules));

        if (!game.Request.LoadsASave)
        {
            needs.StartNewGame();
        }

        var effective = new UnmountedHealth(game.Lifecycle.Health.ReferencePoints);
        var health = new NeedsHealthView(
            new OnNeeds<HealthInputs>(needs, (rules, parts) => new HealthInputs(rules.Needs, parts.Levels, effective)));
        return new SessionWorldStates(
            settlers,
            pregnancies,
            lifecycle,
            needs,
            new ResourceState(game.Table<ResourceDefinition>()),
            new GameStateMachine(status),
            new TerrainGrid(game.Request.Terrain),
            new LifecycleInputs(stages, health));
    }

    public static List<IHashableState> Hashed(SessionWorldStates states) =>
        [states.Lifecycle, states.Needs, states.Resources, states.Status, states.Terrain];

    /// <summary>A state that cannot be saved would only fail at the first save.</summary>
    public static void RequireSavable(IReadOnlyList<IHashableState> states)
    {
        var unsaved = states.Where(state => state is not ISavableState)
            .Select(state => $"'{state.SystemId}'")
            .ToArray();
        if (unsaved.Length > 0)
        {
            throw new InvalidOperationException($"States that cannot be saved: {string.Join(", ", unsaved)}.");
        }
    }

    /// <summary>The handlers of every command, and who hears of each death and birth.</summary>
    public static void Handle(
        CommandQueue queue, SessionBase game, SessionWorldStates states, ResourceCommandContent resources)
    {
        var events = Events(states);
        var traits = new SettlerTraitsRoller(
            game.Random,
            new LifecycleRollPurposes(game.Purposes),
            game.Lifecycle,
            game.Table<SettlerNames>().Get(0));
        queue.RegisterHandler(new CreateFounderHandler(states.Settlers, traits));
        queue.RegisterHandler(new DieHandler(states.Settlers, game.Calendar, events));
        queue.RegisterHandler(new GiveBirthHandler(states.Settlers, traits, events));
        queue.RegisterHandler(new NeedsWorkdayHandlerView(new OnNeeds<SetWorkdayHandler>(
            states.Needs,
            (rules, parts) => new SetWorkdayHandler(
                parts.Workdays,
                new WorkdayDerivation(rules.Schedule, rules.Needs, game.Time.WorldStepSeconds)))));
        var ownership = new ResourceOwnership(resources.Flows);
        ResourceCommands.Handle(queue, states.Resources, ownership, resources.ReturnForms);
        ReservationCommands.Handle(queue, states.Resources.Sites);
        TransferCommands.Handle(queue, states.Resources, ownership);
    }

    private static LifecycleSubscribers Events(SessionWorldStates states)
    {
        // The order of the others is fixed: each only forgets what it keeps of the dead, until the ADR of the bridge
        // with resources (story montaje-012) gives the release on death a single owner.
        var needs = new NeedsEventsView(new OnNeeds<NeedsLifecycleEvents>(
            states.Needs,
            (_, parts) => new NeedsLifecycleEvents(
                parts.Levels,
                parts.Shelter,
                [parts.Rest, parts.Decision, parts.Sources, parts.Water, parts.Death, parts.Alerts])));
        return new LifecycleSubscribers(
            [new DeathSubscriber(NeedsLifecycleEvents.SystemId, needs)],
            [new BirthSubscriber(NeedsLifecycleEvents.SystemId, needs)]);
    }

    private static NeedsParts Needs(SessionBase game, NeedsRules rules)
    {
        var ports = game.Request.Ports;
        var definition = rules.Needs;
        var levels = new NeedLevels(definition);
        var rest = new ExhaustedRest(definition);
        var water = new WaterExtraction(definition, new WaterPorts(ports.Water, ports.HomeCells, AbsentNeedSupply.Instance));
        var scale = new FlowScale(game.Calendar.Factor);
        var service = new NeedService(definition, scale, water, game.StepHours);
        var burning = new FuelBurning(definition, scale, AbsentNeedSupply.Instance);
        var sources = new SourceSelection(
            definition, new ServiceAmounts(service, burning, scale), ports.Sources, ports.Reservations);
        var decision = new ServiceDecision(
            definition,
            rules.Schedule,
            new ServiceDecisionPorts(service, burning, ports.Movement, sources, rest),
            game.Time.WorldStepSeconds);
        return new NeedsParts(
            levels,
            rest,
            decision,
            sources,
            water,
            new ShelterAssignment(ports.HousingPlaces),
            new DeprivationDeath(definition, game.StepHours),
            new NeedAlerts(definition, sources),
            new DayScheduleBook(new WorkdayDerivation(rules.Schedule, definition, game.Time.WorldStepSeconds)));
    }
}
