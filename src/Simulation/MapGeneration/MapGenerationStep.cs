using System.Collections.Generic;
using System.Threading;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A part of one phase of the generator. Steps of the same phase run in the order they are given.</summary>
internal interface IMapGenerationStep
{
    MapGenerationPhase Phase { get; }

    void Run(MapDraft draft, CancellationToken cancellation);
}

/// <summary>The valley while it is being made: it is dropped whole if the generation is cancelled.</summary>
internal sealed class MapDraft(MapGenerationRequest request)
{
    public MapGenerationRequest Request { get; } = request;

    public WorldSeed Seed { get; } = WorldSeed.FromText(request.NormalizedSeedText);

    public MapSkeleton? Skeleton { get; set; }

    public MapRelief? Relief { get; set; }

    public ColumnBase? Column { get; set; }

    public StaticWaterMap? Water { get; set; }

    /// <summary>In canonical order: by set and, within one, in the order they were placed.</summary>
    public IReadOnlyList<GeneratedPlant> Plants { get; set; } = [];
}
