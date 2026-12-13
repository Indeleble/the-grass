using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A cell of the drawn area and the level the order asks for.</summary>
public readonly record struct TargetCell(CellIndex Cell, Elevation Target);

/// <summary>The levels an order leaves, over its area and its batters.</summary>
/// <param name="Cells">The area and the batter cells, in ascending order of cell.</param>
public sealed record TargetSurface(IReadOnlyList<PlannedCell> Cells, Footprint Footprint)
{
    /// <param name="substrates">The catalogue, in the order the substrate numbers of the grid point into.
    /// </param>
    /// <param name="area">The cells of the drawn area, each once, in any order.</param>
    /// <param name="walls">Those built and those of the order; none if left out.</param>
    public static TargetSurface Of(
        ITerrainReader terrain,
        IReadOnlyList<Substrate> substrates,
        double maxBatterWidthM,
        ReadOnlySpan<TargetCell> area,
        StandingWalls? walls = null)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(substrates);

        var planned = new Dictionary<CellIndex, PlannedCell>(area.Length);
        foreach (var (cell, target) in area)
        {
            planned.Add(cell, new PlannedCell(cell, terrain.Surface(cell), target));
        }

        var ground = new ColumnGround(terrain, substrates);
        walls ??= new StandingWalls(terrain.Shape, []);
        var unfit = walls.Bank(terrain, planned, ground.FillRisePerM, maxBatterWidthM);
        var batters = new Batters(terrain, ground, maxBatterWidthM, planned, walls);
        foreach (var edge in planned.Values.OrderBy(cell => cell.Cell.Value))
        {
            batters.GrowFrom(edge);
        }

        PlannedCell[] cells = [.. planned.Values.Concat(batters.Cells).OrderBy(cell => cell.Cell.Value)];
        var footprint = new Footprint(
            [.. cells.Select(cell => cell.Cell)],
            [.. batters.Unlanded.Concat(unfit).Distinct().OrderBy(cell => cell.Value)],
            SlopeCheck.TooSteep(terrain.Shape, ground, planned, walls));

        return new TargetSurface(cells, footprint);
    }
}
