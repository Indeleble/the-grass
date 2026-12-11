using System;
using System.Collections.Generic;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Mods;

/// <summary>A mod that is already loaded, as the host receives it (ADR-0021 D2).</summary>
public readonly record struct LoadedMod(string Id, string Version, IMod Instance);

/// <summary>What the host takes from the game it belongs to.</summary>
/// <param name="Types">The registry of <paramref name="Commands"/>.</param>
/// <param name="PurposeIds">The roll purposes of the game, which those of the mods must not collide with.</param>
/// <param name="ReasonIds">Text ids of the rejection reasons of the commands that mods can send.</param>
public sealed record ModHostGame(
    CommandQueue Commands,
    CommandTypeRegistry Types,
    KeyedRandom Random,
    IReadOnlyCollection<string> PurposeIds,
    WorldTimeParameters Time,
    IReadOnlyDictionary<ReasonCode, string> ReasonIds);

/// <summary>
/// The mods of one game (ADR-0021 D2): initialises them and announces to them in phase 4, always in the ordinal
/// order of their ids. One host per game.
/// </summary>
public sealed class ModHost : IStepProcess
{
    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> on a mod listed twice and
    /// <see cref="KeyNotFoundException"/> on one that is not an emitter of the queue.
    /// </summary>
    public ModHost(ModHostGame game, IEnumerable<LoadedMod> mods) => throw new NotImplementedException();

    public ProcessDescriptor Descriptor => throw new NotImplementedException();

    /// <summary>Calls every mod, once. <paramref name="completedSteps"/> is the step counter of the game.</summary>
    public void Initialize(long completedSteps) => throw new NotImplementedException();

    /// <summary>Phase 4 of a step.</summary>
    public void Run(in StepContext context) => throw new NotImplementedException();

    /// <summary>Where the typed facades of the game send the commands of a mod.</summary>
    public ModCommandBridge BridgeOf(string modId) => throw new NotImplementedException();
}
