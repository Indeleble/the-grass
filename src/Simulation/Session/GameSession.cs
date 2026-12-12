using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>What a host hands over: everything already loaded and validated (ADR-0029, D15).</summary>
public sealed record SessionRequest(
    ContentSet Content,
    string Seed,
    IReadOnlyList<LoadedMod> Mods,
    SessionPorts Ports,
    InitialTerrain Terrain,
    int DeferredDelaySteps)
{
    public long CompletedSteps { get; init; }
}

/// <summary>A call of a mod that failed, and the day of the game it did.</summary>
public readonly record struct ModFailure(string ModId, long Day);

/// <summary>The order the pieces of each step of the mounting are registered in, for a test to vary.</summary>
internal interface IRegistrationOrder
{
    void Reorder<T>(List<T> items);
}

/// <summary>The one composition of a game (ADR-0029).</summary>
public sealed class GameSession
{
    private GameSession()
    {
    }

    public static GameSession Build(SessionRequest request) => throw new NotImplementedException();

    internal static GameSession Build(SessionRequest request, IRegistrationOrder order) =>
        throw new NotImplementedException();

    public SimulationWorld World { get; } = null!;

    public ISimulationView View { get; } = null!;

    public SaveCoordinator Saves { get; } = null!;

    public IReadOnlyList<string> AbsentSystems { get; } = [];

    public IReadOnlyList<LoadedMod> Mods { get; } = [];

    public IReadOnlyList<ModFailure> ModFailures { get; } = [];

    internal CommandTypeRegistry CommandTypes { get; } = null!;

    internal CommandQueue Commands { get; } = null!;

    internal IReadOnlyList<IStepProcess> Processes { get; } = [];

    internal ModHost ModHost { get; } = null!;

    internal NeedsSavableState Needs { get; } = null!;

    internal SettlerTable Settlers { get; } = null!;

    internal KeyedRandom Random { get; } = null!;

    internal RollPurposeRegistry Purposes { get; } = null!;
}
