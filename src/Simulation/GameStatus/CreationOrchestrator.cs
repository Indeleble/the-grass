using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>Builds a new world with the steps of ADR-0024.</summary>
internal sealed class CreationOrchestrator<TWorld>(
    IReadOnlyList<ICreationStep> steps, Func<InitialTerrain, TWorld> mount)
    where TWorld : class, ICreationWorld
{
    private readonly IReadOnlyList<ICreationStep> _steps = steps;
    private readonly Func<InitialTerrain, TWorld> _mount = mount;

    public TWorld? Create(CreationRequest request) => throw new NotImplementedException();
}
