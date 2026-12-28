using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The buildings of a game that has no system of buildings yet.</summary>
public sealed class AbsentRoadBuildings : IRoadObstacleReader
{
    private AbsentRoadBuildings()
    {
    }

    public static AbsentRoadBuildings Instance { get; } = new();

    public DeckObstacle At(CellIndex cell) => DeckObstacle.None;
}

/// <summary>What no deck may pass over (roads rule 9): the buildings and the stockpiles of terraforming.</summary>
public sealed class RoadObstacles : IRoadObstacleReader
{
    private readonly Func<CellIndex, bool> _hasStockpile;
    private readonly IRoadObstacleReader _buildings;

    private RoadObstacles(Func<CellIndex, bool> hasStockpile, IRoadObstacleReader? buildings) =>
        (_hasStockpile, _buildings) = (hasStockpile, buildings ?? AbsentRoadBuildings.Instance);

    /// <summary>Over the stockpiles of the state.</summary>
    public static RoadObstacles Over(Stockpiles stockpiles, IRoadObstacleReader? buildings = null)
    {
        ArgumentNullException.ThrowIfNull(stockpiles);
        return new(stockpiles.Covers, buildings);
    }

    /// <summary>Over the stockpiles as a capture publishes them.</summary>
    public static RoadObstacles Over(
        ImmutableArray<PublishedStockpile> stockpiles, IRoadObstacleReader? buildings = null) =>
        new(cell => stockpiles.Any(stockpile => stockpile.Cells.Contains(cell)), buildings);

    public DeckObstacle At(CellIndex cell)
    {
        var building = _buildings.At(cell);
        if (building != DeckObstacle.None)
        {
            return building;
        }

        return _hasStockpile(cell) ? DeckObstacle.Stockpile : DeckObstacle.None;
    }
}
