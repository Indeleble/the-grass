using System;
using System.Collections.Generic;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Runs the phases of the generation in order (ADR-0009 D1, D12).</summary>
public sealed class MapGenerator : IMapGenerator
{
    internal MapGenerator(IReadOnlyList<IMapGenerationStep> steps) => throw new NotImplementedException();

    public GeneratedMap Generate(
        MapGenerationRequest request,
        IProgress<MapGenerationProgress>? progress,
        CancellationToken cancellation) => throw new NotImplementedException();
}
