using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;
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
public sealed class GameSession
{
    private readonly ModFailureLog _failures = new();

    private GameSession(SessionRequest request, IRegistrationOrder order)
    {
        // 1 and 2: content and chance.
        var time = SessionBase.TableOf<WorldTimeParameters>(request.Content).Get(0);
        Random = new KeyedRandom(WorldSeed.FromText(request.Seed));
        Purposes = RollPurposeRegistry.Validate(PurposeIds);
        var game = new SessionBase(request, time, Random, Purposes);

        // 3: commands.
        var mods = request.Mods.ToList();
        order.Reorder(mods);
        var emitters = SessionCommands.Emitters(mods.Select(mod => mod.Id));
        var resources = game.Table<ResourceDefinition>();

        // No system with code owns a flow yet.
        var flows = new StockFlowOwners(emitters, resources.IdOf);
        flows.Close();
        var content = new ResourceCommandContent(resources, game.Table<ReturnForm>(), flows);
        CommandTypes = SessionCommands.Types(time, content);
        Commands = new CommandQueue(CommandTypes, emitters);
        var codecs = SessionCommands.Codecs(CommandTypes, content);
        SessionCommands.RequireCodecs(CommandTypes, codecs);

        // 4 and 5: states, and the events between systems.
        var channel = new GameStateChannel();
        var states = SessionStates.Build(game, new GameStatePublisher(channel));
        SessionStates.Handle(Commands, game, states, content);
        Settlers = states.Settlers;
        Needs = states.Needs;

        // 6: mods, started before the world because their sections only exist then.
        // [PREGUNTA: the reasons of the mods have no text ids: the codes of each system repeat those of the others]
        ModHost = new ModHost(
            new ModHostGame(
                Commands, CommandTypes, Random, PurposeIds, time, new Dictionary<ReasonCode, string>(), _failures),
            mods);
        ModHost.Initialize(request.CompletedSteps);

        // 7: processes.
        SimulationStep? step = null;
        var processes = SessionProcesses.Build(game, states, Commands, () => step!.StepCount);
        processes.Add(ModHost);
        order.Reorder(processes);
        Processes = processes;

        // 8: publication.
        var publishers = SessionProcesses.Publishers(game, states, channel, order);
        View = publishers.View;

        // 9 and 10: the world and its saves.
        var hashed = SessionStates.Hashed(states);
        hashed.AddRange(ModHost.SaveSections);
        order.Reorder(hashed);
        SessionStates.RequireSavable(hashed);
        SessionProcesses.RequireAudit(hashed, processes);
        step = new SimulationStep(
            time, Commands, processes, publishers, new DeferredDayState(time, request.DeferredDelaySteps));
        World = new SimulationWorld(step, codecs, hashed);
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
    ];

    /// <summary>Throws, naming the piece, on a set that is not complete.</summary>
    public static GameSession Build(SessionRequest request) => Build(request, new AsListed());

    internal static GameSession Build(SessionRequest request, IRegistrationOrder order) => new(request, order);

    public SimulationWorld World { get; }

    public ISimulationView View { get; }

    public SaveCoordinator Saves { get; }

    /// <summary>The systems a neutral stands for, in ordinal order.</summary>
    public IReadOnlyList<string> AbsentSystems { get; }

    /// <summary>The code mods of the game.</summary>
    public IReadOnlyList<LoadedMod> Mods { get; }

    /// <summary>What failed, in the order it did; kept until alerts exists (ADR-0029 D6).</summary>
    public IReadOnlyList<ModFailure> ModFailures => _failures.All;

    internal CommandTypeRegistry CommandTypes { get; }

    internal CommandQueue Commands { get; }

    internal IReadOnlyList<IStepProcess> Processes { get; }

    internal ModHost ModHost { get; }

    internal NeedsSavableState Needs { get; }

    internal SettlerTable Settlers { get; }

    internal KeyedRandom Random { get; }

    internal RollPurposeRegistry Purposes { get; }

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
