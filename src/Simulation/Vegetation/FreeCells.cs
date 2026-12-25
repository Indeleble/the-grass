using System.Collections;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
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

    public IRoadSurfaceReader? Roads { get; init; }

    public WorkOrders? Works { get; init; }

    public IRoadObstacleReader? Buildings { get; init; }
}

/// <summary>Where grass or a plant may grow (vegetation rule 18). Asked of the owners each time: no copy.</summary>
public sealed class FreeCells(FreeCellSources sources)
{
    // A face with a channel takes up its lower cell for sowing (ADR-0008, N1).
    private const CellOccupancy Closed = CellOccupancy.NoSowing | CellOccupancy.ChannelCell;

    public bool IsFree(CellIndex cell) =>
        IsOpen(cell, out _)
        && sources.Stockpiles?.Covers(cell) != true
        && sources.Works?.TryGetUnfinishedAt(cell, out _) != true;

    /// <summary>For whoever goes over the whole map: a cell is free if it is open and not marked. The stockpiles and
    /// the works look through all they have for each cell they are asked about, so they are asked once.</summary>
    /// <param name="taken">One mark per cell, all of them written anew.</param>
    /// <remarks>To be called before the threads start, after any change of the owners: the roads work out their cells
    /// here, and not from several threads at once.</remarks>
    internal void MarkStoresAndWorks(BitArray taken)
    {
        taken.SetAll(false);
        foreach (var id in sources.Stockpiles?.Ids ?? [])
        {
            sources.Stockpiles!.TryGet(id, out var stockpile);
            foreach (var cell in stockpile.Cells)
            {
                taken[cell.Value] = true;
            }
        }

        foreach (var order in sources.Works?.OrdersToPublish() ?? [])
        {
            foreach (var cell in order.Footprint)
            {
                taken[cell] = true;
            }
        }

        sources.Roads?.CoversGround(default);
    }

    /// <summary>Whether nothing takes up the cell but, perhaps, a stockpile or a work.</summary>
    internal bool IsOpen(CellIndex cell, out byte substrateInSight)
    {
        substrateInSight = sources.Terrain.Column(cell).SubstrateInSight;

        return !sources.Substrates[substrateInSight].IsRock
            && HasNoObstacle(cell)
            && !IsUnderWater(cell)
            && sources.Resources?.PileAt(cell) is null
            && !IsBuiltOn(cell);
    }

    // A wall raises the obstacle of its cell.
    private bool HasNoObstacle(CellIndex cell) =>
        (sources.Terrain.Occupancy(cell) & Closed) == CellOccupancy.None
        && sources.Terrain.Effective(cell) == sources.Terrain.Surface(cell);

    private bool IsUnderWater(CellIndex cell) => sources.Water?.At(cell) >= CellWaterState.Wet;

    // Only what lies under the width of a road: grass grows on the batters of its earthworks.
    private bool IsBuiltOn(CellIndex cell) =>
        sources.Roads?.CoversGround(cell) == true
        || (sources.Buildings?.At(cell) ?? DeckObstacle.None) != DeckObstacle.None;
}
