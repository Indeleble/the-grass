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
        CancellationToken cancellation)
    {
        if (Phase != MapGenerationPhase.NotStarted)
        {
            throw new InvalidOperationException($"This valley is already {Phase}: it cannot be generated again.");
        }

        try
        {
            Map = generator.Generate(request, new Relay(this, progress), cancellation);
        }
        catch (OperationCanceledException)
        {
            Phase = MapGenerationPhase.Cancelled;
            throw;
        }

        return Map;
    }

    // Not System.Progress, which reports from another thread: the phase must be current while a step runs.
    private sealed class Relay(ValleyGeneration owner, IProgress<MapGenerationProgress>? next)
        : IProgress<MapGenerationProgress>
    {
        public void Report(MapGenerationProgress value)
        {
            owner.Phase = value.Phase;
            next?.Report(value);
        }
    }
}
