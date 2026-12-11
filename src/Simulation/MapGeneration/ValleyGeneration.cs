using System;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The creation of one valley and the state it is in. It runs once.</summary>
public sealed class ValleyGeneration(IMapGenerator generator)
{
    public MapGenerationPhase Phase { get; private set; }

    public GeneratedMap? Map { get; private set; }

    public GeneratedMap Run(
        MapGenerationRequest request,
        IProgress<MapGenerationProgress>? progress,
        CancellationToken cancellation) => throw new NotImplementedException(generator.ToString());
}
