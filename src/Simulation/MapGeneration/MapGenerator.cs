using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Runs the phases of the generation in order (ADR-0009 D1, D12).</summary>
public sealed class MapGenerator : IMapGenerator
{
    private readonly IReadOnlyList<IMapGenerationStep> _steps;

    internal MapGenerator(IReadOnlyList<IMapGenerationStep> steps) => _steps = steps;

    private static ReadOnlySpan<MapGenerationPhase> WorkingPhases =>
    [
        MapGenerationPhase.Skeleton,
        MapGenerationPhase.Relief,
        MapGenerationPhase.Finishing,
        MapGenerationPhase.StrataAndVegetation,
        MapGenerationPhase.SettlingWater,
    ];

    public GeneratedMap Generate(
        MapGenerationRequest request,
        IProgress<MapGenerationProgress>? progress,
        CancellationToken cancellation)
    {
        Validate(request);
        var draft = new MapDraft(request);
        foreach (var phase in WorkingPhases)
        {
            RunPhase(phase, draft, progress, cancellation);
        }

        progress?.Report(new MapGenerationProgress(MapGenerationPhase.Ready, 1, 1));
        return new GeneratedMap(draft.Seed);
    }

    private static void Validate(MapGenerationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.NormalizedSeedText);
        var offered = request.Data.River.MapSizeM;
        if (request.MapSizeM != offered)
        {
            throw new ArgumentException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"A map of {request.MapSizeM} m is not offered: the size is {offered} m."),
                nameof(request));
        }
    }

    private void RunPhase(
        MapGenerationPhase phase,
        MapDraft draft,
        IProgress<MapGenerationProgress>? progress,
        CancellationToken cancellation)
    {
        var steps = _steps.Where(step => step.Phase == phase).ToList();

        // An empty phase counts as one part, so that its fraction is defined.
        var total = Math.Max(steps.Count, 1);
        progress?.Report(new MapGenerationProgress(phase, 0, total));
        cancellation.ThrowIfCancellationRequested();
        for (var done = 0; done < total; done++)
        {
            if (done < steps.Count)
            {
                steps[done].Run(draft, cancellation);
            }

            cancellation.ThrowIfCancellationRequested();
            progress?.Report(new MapGenerationProgress(phase, done + 1, total));
        }
    }
}
