using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// "cobertura_orilla" (hydrology F4): the mean cover of the cells around one with a sheet, where the cells
/// with visible water count as having none.
/// </summary>
public static class ShoreCover
{
    /// <summary>The cover, in Q16, of the cells within the radius, the cell itself left out.</summary>
    /// <param name="radiusCells">"radio_orilla_m" in cells.</param>
    /// <param name="coverQ16">The published cover of every cell.</param>
    /// <param name="visibleWaterUnits">A sheet at least this deep is visible water.</param>
    public static int At(
        GridShape shape, CellIndex cell, int radiusCells, ReadOnlySpan<int> coverQ16, WaterState sheet, int visibleWaterUnits)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(radiusCells);

        var column = cell.Value % shape.WidthCells;
        var row = cell.Value / shape.WidthCells;
        long sum = 0;
        var count = 0;
        for (var dRow = -radiusCells; dRow <= radiusCells; dRow++)
        {
            for (var dColumn = -radiusCells; dColumn <= radiusCells; dColumn++)
            {
                var inRadius = ((dRow * dRow) + (dColumn * dColumn)) <= radiusCells * radiusCells;
                if (!inRadius || (dRow == 0 && dColumn == 0) || !Exists(shape, column + dColumn, row + dRow))
                {
                    continue;
                }

                var neighbour = new CellIndex(((row + dRow) * shape.WidthCells) + column + dColumn);
                count++;
                sum += sheet.WaterAt(neighbour) >= visibleWaterUnits ? 0 : coverQ16[neighbour.Value];
            }
        }

        return count == 0 ? 0 : (int)(sum / count);
    }

    private static bool Exists(GridShape shape, int column, int row) =>
        column >= 0 && column < shape.WidthCells && row >= 0 && row < shape.HeightCells;
}
