using System;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Lays the column of strata of every cell by its form of the valley (rule 6).</summary>
internal sealed class StrataAssignment(StrataParameters parameters)
{
    public ColumnBase Assign(
        MapGenerationData data, MapSkeleton skeleton, MapRelief relief, CancellationToken cancellation) =>
        throw new NotImplementedException(parameters.SubstrateIds[0]);
}

internal sealed class StrataStep(StrataParameters parameters) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.StrataAndVegetation;

    public void Run(MapDraft draft, CancellationToken cancellation) =>
        draft.Column = new StrataAssignment(parameters)
            .Assign(draft.Request.Data, draft.Skeleton!, draft.Relief!, cancellation);
}
