using System;
using System.Collections.Generic;
using System.Threading;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The plants that help the start (rule 8; CA-11a, CA-11b, CA-11c, CA-11j and CA-11l).</summary>
internal static class StarterVegetation
{
    public static IReadOnlyList<GeneratedPlant> Place(
        MapGenerationData data, MapSkeleton skeleton, PlantViability viability, VegetationCatalogue catalogue,
        Rolls rolls) =>
        throw new NotImplementedException();
}

internal sealed class VegetationStep(MapGenRollPurposes purposes, VegetationCatalogue catalogue) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.StrataAndVegetation;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var viability = new PlantViability(draft.Relief!, draft.Column!, draft.Water!, catalogue);
        var rolls = new Rolls(new KeyedRandom(draft.Seed), purposes.ForStarterPlants);
        draft.Plants = StarterVegetation.Place(draft.Request.Data, draft.Skeleton!, viability, catalogue, rolls);
    }
}
