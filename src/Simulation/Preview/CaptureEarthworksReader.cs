using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>
/// The earthworks of a road segment, priced over a capture with the validation of the state itself (ADR-0016
/// D8): the same rules over the orders, walls and stores the step published. It reads no water.
/// </summary>
public sealed class CaptureEarthworksReader : IRoadEarthworksReader
{
    private readonly WorkOrderValidation _validation;

    public CaptureEarthworksReader(
        ITerrainReader terrain,
        IReadOnlyList<Substrate> substrates,
        TerraformingParameters parameters,
        PublishedEarthworks earthworks)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(substrates);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(earthworks);
        var stores = new CaptureStores(earthworks);
        _validation = new WorkOrderValidation(
            terrain, substrates, parameters, new CaptureWorkOrderSites(earthworks), stores, stores);
    }

    public WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default) =>
        RoadWorkOrders.EvaluateWith(_validation, group, surface, platforms, nodes);
}
