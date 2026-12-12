using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;

namespace TheGrass.Simulation.Saving;

/// <summary>How the state is taken out of the live systems (ADR-0012 D9).</summary>
public enum SaveMode
{
    /// <summary>The state is copied at the boundary and serialised from the copy.</summary>
    Background,

    /// <summary>The live state is serialised while the world waits.</summary>
    Frozen,
}

/// <summary>A save that has been asked for.</summary>
public sealed class SaveTicket
{
    /// <summary>Null until the save is served.</summary>
    public StateSectionSet? Sections { get; internal set; }
}

/// <summary>
/// Saves a world only between two steps and restores it (ADR-0012 D2). <see cref="RequestSave"/> belongs to the
/// simulation thread; any other one saves through <see cref="TakeBetweenSteps"/>.
/// </summary>
public sealed class SaveCoordinator(SimulationWorld world)
{
    /// <summary>
    /// Between steps, as in a pause, the save is served before this returns; in the middle of a step, once the step
    /// has ended.
    /// </summary>
    public SaveTicket RequestSave(SaveMode mode)
    {
        var ticket = new SaveTicket();
        world.AtBoundary(() => ticket.Sections = Capture(mode)());
        return ticket;
    }

    /// <summary>
    /// The save for a thread that is not the simulation's (ADR-0029 D9). Only what has to see the world standing still
    /// runs between the two steps; the rest runs on the caller.
    /// </summary>
    public StateSectionSet TakeBetweenSteps(ISimulationRunner runner, SaveMode mode) =>
        runner.RunBetweenSteps(() => Capture(mode))();

    private Func<StateSectionSet> Capture(SaveMode mode)
    {
        var systems = world.SavableStates();
        var finished = systems.OfType<GameStateMachine>().Any(game => game.Status == GameStatus.Finished);
        return StateSectionSet.Capture(systems, world.StepCount, mode, finished);
    }

    /// <summary>
    /// Imports into <paramref name="target"/>, a world that has just been built. Throws
    /// <see cref="System.IO.InvalidDataException"/> on sections it cannot load; the world is then unusable.
    /// </summary>
    public static void Restore(StateSectionSet save, SimulationWorld target, ILoadContext context) =>
        save.Restore(target.SavableStates(), _ => context);
}
