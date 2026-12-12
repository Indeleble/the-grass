using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>
/// Builds a new world with the steps of ADR-0024 and hands it over stopped at step 0: a game is paused while no step
/// is authorised, and the speed it is paused at belongs to the host.
/// </summary>
internal sealed class CreationOrchestrator<TWorld>
    where TWorld : class, ICreationWorld
{
    private readonly IReadOnlyList<ICreationStep> _steps;
    private readonly Func<InitialTerrain, TWorld> _mount;

    /// <summary>
    /// <paramref name="mount"/> builds the world on the generated terrain. Throws <see cref="ArgumentException"/>
    /// unless there is exactly one step of each phase, in their order.
    /// </summary>
    public CreationOrchestrator(IReadOnlyList<ICreationStep> steps, Func<InitialTerrain, TWorld> mount)
    {
        var phases = steps.Select(step => step.Phase).ToArray();
        if (!phases.SequenceEqual(Enum.GetValues<CreationPhase>()))
        {
            throw new ArgumentException(
                $"The creation needs one step of each phase, in order; it got: {string.Join(", ", phases)}.",
                nameof(steps));
        }

        _steps = steps;
        _mount = mount;
    }

    /// <returns>The delivered world, or null if the creation failed: nothing is published of it.</returns>
    // Why it failed, and what a step that throws does, come with story estado-de-la-partida 005.
    public TWorld? Create(CreationRequest request)
    {
        var context = new CreationContext(request);
        TWorld? world = null;
        foreach (var step in _steps)
        {
            var result = step.Run(context);
            if (!result.Succeeded || context.HasFailed)
            {
                return null;
            }

            if (step.Phase == CreationPhase.Generation)
            {
                if (result.Terrain is not { } terrain)
                {
                    return null;
                }

                world = Mount(terrain, context);
            }
        }

        return context.ApplyPendingCommands() ? Deliver(world!) : null;
    }

    private static TWorld Deliver(TWorld world)
    {
        world.Status.TryChangeTo(GameStatus.InProgress);
        world.Deliver();
        return world;
    }

    private TWorld Mount(InitialTerrain terrain, CreationContext context)
    {
        var world = _mount(terrain);
        world.Status.TryChangeTo(GameStatus.Creating);
        context.Attach(world);
        return world;
    }
}
