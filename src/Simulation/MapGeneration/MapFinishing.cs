using System;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The finishing of rule 5: it corrects the ground outside the pieces.</summary>
internal static class MapFinishing
{
    /// <summary>Which cells are pieces, which no correction touches.</summary>
    public static bool[] Pieces(MapSkeleton skeleton, MapGenerationData data, MapRelief relief, double bankFlatWidthM) =>
        throw new NotImplementedException();
}

/// <param name="bankFlatWidthM">As in <see cref="SkeletonStep"/>.</param>
internal sealed class FinishingStep(double bankFlatWidthM) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Finishing;

    public void Run(MapDraft draft, CancellationToken cancellation) =>
        throw new NotImplementedException($"{bankFlatWidthM}");
}
