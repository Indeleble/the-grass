using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>What a host hands over: everything already loaded and validated (ADR-0029 D2, D3).</summary>
/// <param name="Content">The content of the base game and of the data mods.</param>
/// <param name="Seed">The only source of chance of the game.</param>
/// <param name="Mods">The code mods, already loaded.</param>
/// <param name="Ports">The systems with no code yet, neutral by default.</param>
/// <param name="Terrain">Generated when a game is created and read from the save when it is loaded.</param>
/// <param name="DeferredDelaySteps">R of the water, from data: how long after it a deferred day close runs.</param>
// [PREGUNTA: aplicada la recomendada — R is asked of the host because its record lives in Content, which
// Simulation does not see]
public sealed record SessionRequest(
    ContentSet Content,
    string Seed,
    IReadOnlyList<LoadedMod> Mods,
    SessionPorts Ports,
    InitialTerrain Terrain,
    int DeferredDelaySteps)
{
    /// <summary>The step counter the mods start at: 0 when creating, that of the save when loading.</summary>
    public long CompletedSteps { get; init; }

    /// <summary>The world is mounted to restore a save into it, so no game is started on it.</summary>
    public bool LoadsASave { get; init; }

    /// <summary>The time of a save, which rules over that of <see cref="Content"/>; null when creating.</summary>
    internal WorldTimeParameters? SavedTime { get; init; }
}

/// <summary>A call of a mod that failed, and the day of the game it did.</summary>
public readonly record struct ModFailure(string ModId, long Day);

/// <summary>The order the pieces of the mounting are registered in, for a test to vary.</summary>
internal interface IRegistrationOrder
{
    void Reorder<T>(List<T> items);
}

/// <summary>
/// The one composition of a game (ADR-0029): it mounts, in the order of D3, a world that is stopped at step 0 and
/// has neither settlers nor resources. It holds no rules and no design values.
/// </summary>
public sealed class GameSession : ICreationWorld
{
    private readonly ModFailureLog _failures = new();
    private readonly WorldTimeParameters _time;
    private readonly SessionWaterSettlement _settlement;

    private GameSession(SessionRequest request, IRegistrationOrder order)
    {
        // 1 and 2: content and chance.
        var time = request.SavedTime ?? SessionBase.TableOf<WorldTimeParameters>(request.Content).Get(0);
        Random = new KeyedRandom(WorldSeed.FromText(request.Seed));
        Purposes = ValidatePurposes();
        var game = new SessionBase(request, time, Random, Purposes);
        _time = time;
        Calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);

        // 3: commands.
        var mods = request.Mods.ToList();
        order.Reorder(mods);
        var commands = SessionCommands.Mount(game, mods.Select(mod => mod.Id));
        CommandTypes = commands.Types;
        Commands = commands.Queue;

        // 4 and 5: states, and the events between systems.
        var channel = new GameStateChannel();
        var states = SessionStates.Build(game, new GameStatePublisher(channel));

        // Before the handlers: those of terraforming read the water.
        var water = SessionWater.Mount(game, states.Terrain);
        Water = water.Processes;
        WaterSimulation = water.Simulation;
        _settlement = new SessionWaterSettlement(game, states.Terrain, water);
        RoadFootprints = new DeferredRoadFootprints(request.Ports.RoadFootprints);
        Terraforming = SessionTerraforming.Mount(game, states, Water.Publication, RoadFootprints);
        Roads = SessionRoads.Mount(game, states, Terraforming);

        // The roads are mounted now; unless a host gave its own, terraforming reads them.
        if (RoadFootprints.Target is AbsentRoadFootprints)
        {
            RoadFootprints.Target = Roads.Footprints;
        }

        Vegetation = SessionVegetation.Mount(
            game,
            new CellOwners(states.Terrain, states.Resources.Sites, Water.CellStates, Terraforming) { Roads = Roads });

        SessionStates.Handle(Commands, game, states, commands.Resources, Terraforming);
        Roads.Handle(Commands);
        Settlers = states.Settlers;
        Needs = states.Needs;
        Health = states.Inputs.Health;
        Status = states.Status;

        // 6: mods, started before the world because their sections only exist then.
        // [PREGUNTA: the reasons of the mods have no text ids: the codes of each system repeat those of the others]
        ModHost = StartMods(game, mods);

        // 7: processes.
        SimulationStep? step = null;
        var processes = SessionProcesses.Build(game, states, Commands, () => step!.StepCount);
        processes.AddRange(Water.All);
        processes.AddRange(Terraforming.Processes(Commands));
        processes.AddRange(Roads.Processes);
        processes.AddRange(Vegetation.Processes);
        processes.Add(ModHost);
        order.Reorder(processes);
        Processes = processes;

        // 8: publication.
        var publishers = SessionProcesses.Publishers(game, states, Terraforming, Commands, channel, order);
        publishers.Register(water.Ceiling);
        publishers.Register(Roads.Publisher);
        Publishers = publishers;
        Terrain = states.Terrain;
        View = publishers.View;

        // 9 and 10: the world and its saves.
        var hashed = SessionStates.Hashed(states, Terraforming);
        hashed.Add(Water.State);
        hashed.AddRange(Roads.States);
        hashed.AddRange(Vegetation.States);
        hashed.AddRange(ModHost.SaveSections);
        order.Reorder(hashed);
        SessionStates.RequireSavable(hashed);
        SessionProcesses.RequireAudit(hashed, processes);
        step = new SimulationStep(
            time, Commands, processes, publishers, new DeferredDayState(time, request.DeferredDelaySteps));
        World = new SimulationWorld(step, commands.Codecs, hashed);
        Saves = new SaveCoordinator(World);

        Mods = [.. request.Mods];
        AbsentSystems = SessionProcesses.AbsentSystems(request.Ports, processes);
    }

    private static string[] PurposeIds { get; } =
    [
        GameRollPurposes.Founder,
        .. LifecycleRollPurposes.TextIds,
        DailyDeathRoll.PurposeId,
        PartnerRoll.PurposeId,
        PartnerRoll.PickPurposeId,
        ConceptionRoll.PurposeId,
        .. MapGenRollPurposes.TextIds,
        .. HydrologyRollPurposes.TextIds,
    ];

    /// <summary>The roll purposes of the game, for what has to roll before a world is mounted.</summary>
    public static RollPurposeRegistry ValidatePurposes() => RollPurposeRegistry.Validate(PurposeIds);

    /// <summary>Throws, naming the piece, on a set that is not complete.</summary>
    public static GameSession Build(SessionRequest request) => Build(request, new AsListed());

    internal static GameSession Build(SessionRequest request, IRegistrationOrder order) => new(request, order);

    public SimulationWorld World { get; }

    /// <summary>The calendar of the game, which the clock of steps of the host needs (ADR-0002 D7).</summary>
    public Calendar Calendar { get; }

    public ISimulationView View { get; }

    /// <summary>The substrate text ids, in the order the published substrate bytes point into.</summary>
    public IReadOnlyList<string> SubstrateIds => Terrain.SubstrateIds;

    /// <summary>Where the player's orders go in, from any thread; what they gave is in the publications.</summary>
    public IPlayerCommandInbox PlayerInbox => Commands.PlayerInbox;

    public SaveCoordinator Saves { get; }

    /// <summary>The systems a neutral stands for, in ordinal order.</summary>
    public IReadOnlyList<string> AbsentSystems { get; }

    /// <summary>The code mods of the game.</summary>
    public IReadOnlyList<LoadedMod> Mods { get; }

    /// <summary>What failed, in the order it did; kept until alerts exists (ADR-0029 D6).</summary>
    public IReadOnlyList<ModFailure> ModFailures => _failures.All;

    /// <summary>What the audit found not to hold, and the step it first saw each at.</summary>
    public IReadOnlyList<RecordedViolation> ConservationViolations =>
        Processes.OfType<ConservationCheck>().Single().Violations;

    /// <summary>The commands the game has turned down, counted.</summary>
    public RejectionCounters Rejections => Commands.Rejections;

    internal CommandTypeRegistry CommandTypes { get; }

    internal CommandQueue Commands { get; }

    internal IReadOnlyList<IStepProcess> Processes { get; }

    internal ModHost ModHost { get; }

    internal NeedsSavableState Needs { get; }

    internal SettlerTable Settlers { get; }

    internal IHealthInputs Health { get; }

    internal GameStateMachine Status { get; }

    internal KeyedRandom Random { get; }

    internal PublisherRegistry Publishers { get; }

    internal TerrainGrid Terrain { get; }

    internal WaterProcesses Water { get; }

    internal WaterSimulation WaterSimulation { get; }

    /// <summary>Fills a game that has not run a step with its settled water (hydrology rule 16).</summary>
    /// <exception cref="InvalidOperationException">The game has run a step.</exception>
    internal void SettleWater()
    {
        if (World.StepCount != 0)
        {
            throw new InvalidOperationException($"A game at step {World.StepCount} cannot settle its water.");
        }

        _settlement.Settle();
    }

    internal RollPurposeRegistry Purposes { get; }

    internal SessionTerraforming Terraforming { get; }

    internal SessionRoads Roads { get; }

    internal SessionVegetation Vegetation { get; }

    /// <summary>What a view evaluates a roads plan with: the rules of the handlers and the readers of a capture.</summary>
    public RoadPlanning RoadPlanning => Roads.Planning;

    /// <summary>What terraforming reads the roads through; whoever mounts them sets its target.</summary>
    internal DeferredRoadFootprints RoadFootprints { get; }

    CommandQueue ICreationWorld.Commands => Commands;

    GameStateMachine ICreationWorld.Status => Status;

    long ICreationWorld.StepCount => World.StepCount;

    void ICreationWorld.Deliver() => Deliver();

    /// <summary>
    /// Hands a game that has not run a step here over to the view (ADR-0024 D5): it stands at its step and is
    /// published whole.
    /// </summary>
    internal void Deliver()
    {
        var calendar = Calendar;
        var step = World.StepCount;
        var date = calendar.DateAt(step);

        // The context the step it stands at had when it ended.
        Publishers.StandAt(new StepContext(
            step,
            _time.WorldStepSeconds,
            calendar.DateAt(long.Max(step - 1, 0)),
            date,
            step,
            NaturalDays.At(calendar, step),
            date.SecondOfDay == 0));
        View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        Publishers.PublishBetweenSteps();
    }

    private ModHost StartMods(SessionBase game, List<LoadedMod> mods)
    {
        var host = new ModHost(
            new ModHostGame(
                Commands,
                CommandTypes,
                Random,
                PurposeIds,
                game.Time,
                new Dictionary<ReasonCode, string>(),
                _failures),
            mods);
        host.Initialize(game.Request.CompletedSteps);
        return host;
    }

    private sealed class ModFailureLog : IModFailureSink
    {
        private readonly List<ModFailure> _all = [];

        public IReadOnlyList<ModFailure> All => _all;

        public void ModFailed(string modId, long day) => _all.Add(new ModFailure(modId, day));
    }

    private sealed class AsListed : IRegistrationOrder
    {
        public void Reorder<T>(List<T> items)
        {
        }
    }
}
