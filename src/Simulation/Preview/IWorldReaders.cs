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

/// <summary>What the earthworks of a terraforming plan would be, without ordering them: the query of
/// <see cref="WorkOrderValidation"/>, over what a capture has published.</summary>
public interface ITerraformingReader
{
    WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default);
}

/// <summary>The water of today, which a roads plan only shows: no rule of it reads the water (roads rule 9).
/// </summary>
public interface IRoadWaterReader
{
    int DepthMm(CellIndex cell);
}

/// <summary>What stands on a cell that no deck may pass over (roads rule 9).</summary>
public enum DeckObstacle
{
    None,
    Building,
    Stockpile,
}

/// <summary>The buildings and stockpiles, as a footbridge plan reads them.</summary>
public interface IRoadObstacleReader
{
    DeckObstacle At(CellIndex cell);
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

    /// <summary>Only the readers that price a terraforming plan have it.</summary>
    ITerraformingReader Terraforming =>
        throw new NotSupportedException("These readers cannot evaluate a terraforming plan.");

    /// <summary>Only the readers that show the water have it.</summary>
    IRoadWaterReader? Water => null;

    /// <summary>Only the readers of a world with buildings and stockpiles have it.</summary>
    IRoadObstacleReader? Obstacles => null;
}
