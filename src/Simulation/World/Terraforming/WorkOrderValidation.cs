using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What an order would be if confirmed now.</summary>
/// <param name="Reason"><see cref="ReasonCode.None"/> if it can be built.</param>
/// <param name="Footprint">The area and the batters, in ascending order of cell.</param>
public sealed record WorkOrderEvaluation(
    ReasonCode Reason, IReadOnlyList<CellIndex> Footprint, IReadOnlyList<SegmentDefinition> Segments)
{
    public bool IsBuildable => Reason == ReasonCode.None;

    public Duration Work => throw new NotImplementedException();
}

/// <summary>Whether an order can be built. It reads the ground, what stands on it and the other orders; never
/// the water of the moment (terraforming, rule 14).</summary>
public sealed class WorkOrderValidation(
    ITerrainReader terrain,
    IReadOnlyList<Substrate> substrates,
    TerraformingParameters parameters,
    WorkOrders orders)
{
    public WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area) =>
        throw new NotImplementedException($"{terrain}{substrates}{parameters}{orders}");
}
