using System;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>Publishes, as phase 1 closes, what its commands changed.</summary>
public sealed class TerrainChangeRecorder : IStepProcess
{
    internal TerrainChangeRecorder()
    {
    }

    public ProcessDescriptor Descriptor => throw new NotImplementedException();

    public TerrainChangeSet Changes => throw new NotImplementedException();

    public void Run(in StepContext context) => throw new NotImplementedException();
}
