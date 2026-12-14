using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>What the earthworks of a road segment would be, without ordering them: the query of
/// <see cref="IRoadWorkOrders"/>, with the same signature.</summary>
public interface IRoadEarthworksReader
{
    WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default);
}

/// <summary>The water of today, which a roads plan only shows: no rule of it reads the water (roads rule 9).
/// </summary>
public interface IRoadWaterReader
{
    int DepthMm(CellIndex cell);
}

/// <summary>
/// Everything a plan evaluator may read of the world (ADR-0016 D8). Each owner of a plan type adds here the
/// reading interfaces its rules need, so that the readers of the state and those of a capture offer the same.
/// </summary>
public interface IWorldReaders
{
    IRoadNetworkReader Roads { get; }

    ITerrainReader Terrain { get; }

    /// <summary>Only the readers that price a roads plan have it.</summary>
    IRoadEarthworksReader Earthworks =>
        throw new NotSupportedException("These readers cannot evaluate the earthworks of a road.");

    /// <summary>Only the readers that show the water have it.</summary>
    IRoadWaterReader? Water => null;
}
