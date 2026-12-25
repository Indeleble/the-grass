using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>What the grass of a map lives on.</summary>
/// <param name="FertilityBySubstrate">In load order, as the columns of the terrain number the substrates. That of a
/// rock is never read.</param>
public sealed record HerbaceousConditions(
    FreeCells FreeCells, IReadOnlyList<double> FertilityBySubstrate, HerbParameters Herb);

/// <summary>The grass of the whole map, day after day (vegetation, rules 15, 21 and 24; F8).</summary>
public sealed class HerbaceousDayStep
{
    private readonly HerbaceousLayer _layer;

    public HerbaceousDayStep(HerbaceousLayer layer, HerbaceousConditions conditions, IOrganicMatterInput organicMatter)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(organicMatter);

        _layer = layer;
    }

    /// <summary>Moves every cell towards the cover that its place allows today.</summary>
    /// <param name="elapsedNaturalDays">Of the step, which on the first day are fewer.</param>
    public void Run(double elapsedNaturalDays, ICellMoisture moisture, IPartitionRunner runner)
    {
        _ = _layer;
    }

    /// <summary>Takes away at once the grass, green and dry, of the cells that a work has changed.</summary>
    /// <remarks>Its cost is that of the cells it is given, not that of the map.</remarks>
    public void Clear(IEnumerable<CellIndex> cells)
    {
        _ = _layer;
    }
}
