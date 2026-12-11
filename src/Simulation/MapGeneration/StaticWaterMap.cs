using System;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The cells of each form of the ground meant for water, which never change after the generation (rule 7): the
/// beds and the hollows, never the water, whose state belongs to hydrology. Every list is by cell index.
/// </summary>
/// <param name="Pond">The hollow of the start pond with its connection to the channel.</param>
/// <param name="Entries">The cells of the edge of the map where the channel comes in.</param>
/// <param name="Exits">The cells of the edge of the map where it goes out.</param>
internal sealed record StaticWaterMap(
    int[] Channel, int[] Wadis, int[] Meanders, int[] Pond, int[] Entries, int[] Exits)
{
    public static StaticWaterMap Of(MapSkeleton skeleton, MapRelief relief) =>
        throw new NotImplementedException();
}

internal sealed class StaticWaterStep : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.StrataAndVegetation;

    public void Run(MapDraft draft, CancellationToken cancellation) =>
        draft.Water = StaticWaterMap.Of(draft.Skeleton!, draft.Relief!);
}
