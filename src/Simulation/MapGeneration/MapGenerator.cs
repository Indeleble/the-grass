using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Runs the phases of the generation in order (ADR-0009 D1, D12).</summary>
public sealed class MapGenerator : IMapGenerator
{
    private readonly IReadOnlyList<IMapGenerationStep> _steps;
    private readonly IReadOnlyList<string> _speciesIds;

    internal MapGenerator(IReadOnlyList<IMapGenerationStep> steps, IReadOnlyList<string>? speciesIds = null)
    {
        _steps = steps;
        _speciesIds = speciesIds ?? [];
    }

    /// <summary>The generator of the game, with the steps written so far.</summary>
    /// <param name="bankFlatWidthM">"separacion_nodos_min_m" of logistics, which the roads own.</param>
    /// <param name="strata">The substrates of the catalogue and the thickness of the layer.</param>
    /// <param name="plants">The species of the vegetation and the calendar factor.</param>
    public static MapGenerator Create(
        RollPurposeRegistry purposes, double bankFlatWidthM, StrataParameters strata, VegetationCatalogue plants)
    {
        var rolls = new MapGenRollPurposes(purposes);
        var relief = new ReliefStep(
            draft => new GradientNoise(
                new Rolls(new KeyedRandom(draft.Seed), rolls.ForNoise),
                draft.Request.Data.River.MapSizeM,
                draft.Request.Data.TechnicalShape),
            Environment.ProcessorCount);
        IMapGenerationStep[] steps =
        [
            new SkeletonStep(rolls, bankFlatWidthM),
            relief,
            new FinishingStep(rolls, bankFlatWidthM),
            new StrataStep(strata),
            new StaticWaterStep(),
            new VegetationStep(rolls, plants),
        ];
        return new(steps, plants.SpeciesIds);
    }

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
        return new GeneratedMap(draft.Seed, ContentOf(draft));
    }

    // Null for a generator without all its phases, which only tests build.
    private ValleyContent? ContentOf(MapDraft draft) =>
        draft is { Skeleton: { } skeleton, Relief: { } relief, Column: { } column, Water: { } water }
            ? new ValleyContent(skeleton, relief, column, water, draft.Plants, _speciesIds)
            : null;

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
