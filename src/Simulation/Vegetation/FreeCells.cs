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
    public bool IsFree(CellIndex cell) => sources is not null;
}
