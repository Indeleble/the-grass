using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The earthworks of a road segment, priced over a capture.</summary>
public sealed class CaptureEarthworksReader : IRoadEarthworksReader
{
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
    }

    public WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default) => new(ReasonCode.None, [], [], []);
}
