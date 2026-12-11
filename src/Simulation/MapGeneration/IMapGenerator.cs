using System;
using System.Threading;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The phase under way and how many of its parts are done (ADR-0009 D12).</summary>
public readonly record struct MapGenerationProgress(MapGenerationPhase Phase, int Done, int Total);

public interface IMapGenerator
{
    /// <summary>Pure: the same request gives the same result. A cancelled call leaves nothing behind.</summary>
    GeneratedMap Generate(
        MapGenerationRequest request,
        IProgress<MapGenerationProgress>? progress,
        CancellationToken cancellation);
}

/// <summary>The immutable result of a generation (ADR-0009 D11). Later phases add their data.</summary>
public sealed class GeneratedMap
{
    internal GeneratedMap(WorldSeed seed) => Seed = seed;

    public WorldSeed Seed { get; }
}
