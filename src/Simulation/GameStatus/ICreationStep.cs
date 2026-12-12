using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>The phases of the creation, in the order they run (ADR-0024 D1). The code fixes it, not data/.</summary>
internal enum CreationPhase
{
    Validation,
    Generation,
    Settlement,
    Campsite,
    Founders,
}

/// <summary>How one step ended. Why it failed is not told yet (story estado-de-la-partida 005).</summary>
/// <param name="Terrain">Only the generation gives one: the world is mounted on it.</param>
internal readonly record struct CreationStepResult(bool Succeeded, InitialTerrain? Terrain)
{
    public static CreationStepResult Done => new(true, null);

    public static CreationStepResult Failed => new(false, null);

    public static CreationStepResult Generated(InitialTerrain terrain) => new(true, terrain);
}

internal interface ICreationStep
{
    CreationPhase Phase { get; }

    CreationStepResult Run(ICreationContext context);
}

/// <summary>What the orchestrator gives to every step.</summary>
internal interface ICreationContext
{
    CreationRequest Request { get; }

    /// <summary>
    /// Sends the commands of the creation. There is a world to send them to only after the generation: before,
    /// sending makes the creation fail.
    /// </summary>
    ICommandSink Commands { get; }

    /// <summary>What the commands sent through <see cref="Commands"/> gave, once applied.</summary>
    ICommandOutcomes Outcomes { get; }

    /// <summary>
    /// Applies every pending command, and what their handlers send, without advancing the step counter. False if
    /// any was rejected, or if they never run out: the creation has failed.
    /// </summary>
    bool ApplyPendingCommands();
}

/// <summary>What the orchestrator needs of the world mounted on the generated terrain (ADR-0029 D2).</summary>
internal interface ICreationWorld
{
    CommandQueue Commands { get; }

    GameStateMachine Status { get; }

    long StepCount { get; }

    /// <summary>Publishes the world whole, at the step it stands at.</summary>
    void Deliver();
}
