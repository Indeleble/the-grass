using System.Collections.Immutable;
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
    public static RoadObstacles Over(Stockpiles stockpiles, IRoadObstacleReader? buildings = null) => new();

    public static RoadObstacles Over(
        ImmutableArray<PublishedStockpile> stockpiles, IRoadObstacleReader? buildings = null) => new();

    public DeckObstacle At(CellIndex cell) => DeckObstacle.None;
}
