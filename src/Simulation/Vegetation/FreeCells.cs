using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// The owners of what may take up a cell. Only the ground is always there: an owner that a world does not have
/// takes up nothing.
/// </summary>
/// <param name="Substrates">In load order, as the columns of the terrain number them.</param>
public sealed record FreeCellSources(ITerrainReader Terrain, IReadOnlyList<Substrate> Substrates)
{
    public CellWaterStates? Water { get; init; }

    /// <summary>For the loose piles.</summary>
    public ResourceSites? Resources { get; init; }

    public Stockpiles? Stockpiles { get; init; }

    public IRoadFootprintReader? Roads { get; init; }

    public WorkOrders? Works { get; init; }

    public IRoadObstacleReader? Buildings { get; init; }
}

/// <summary>Where grass or a plant may grow (vegetation rule 18). Asked of the owners each time: no copy.</summary>
public sealed class FreeCells(FreeCellSources sources)
{
    // A face with a channel takes up its lower cell for sowing (ADR-0008, N1).
    private const CellOccupancy Closed = CellOccupancy.NoSowing | CellOccupancy.ChannelCell;

    public bool IsFree(CellIndex cell) => IsOpenSoil(cell) && !IsUnderWater(cell) && !IsTaken(cell);

    // A wall raises the obstacle of its cell, and a face of rock stands where rock shows.
    private bool IsOpenSoil(CellIndex cell)
    {
        var terrain = sources.Terrain;
        return !sources.Substrates[terrain.Column(cell).SubstrateInSight].IsRock
            && (terrain.Occupancy(cell) & Closed) == CellOccupancy.None
            && terrain.Effective(cell) == terrain.Surface(cell);
    }

    private bool IsUnderWater(CellIndex cell) => sources.Water?.At(cell) >= CellWaterState.Wet;

    private bool IsTaken(CellIndex cell) =>
        sources.Resources?.PileAt(cell) is not null
        || sources.Stockpiles?.Covers(cell) == true
        || sources.Works?.TryGetUnfinishedAt(cell, out _) == true
        || IsRoad(cell)
        || (sources.Buildings?.At(cell) ?? DeckObstacle.None) != DeckObstacle.None;

    // Only what lies under the width of a road: grass grows on the batters of its earthworks.
    private bool IsRoad(CellIndex cell)
    {
        if (sources.Roads is null)
        {
            return false;
        }

        foreach (var segment in sources.Roads.At(cell))
        {
            if (segment.Status != RoadSegmentStatus.NotStarted && segment.Strip.Contains(cell))
            {
                return true;
            }
        }

        return false;
    }
}
