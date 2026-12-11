using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// Where a species may be placed (F4 of vegetation, with the provisional contract): on a substrate it admits, at
/// a distance in its band from the channel and the pond, and never in the water forms themselves.
/// </summary>
internal sealed class PlantViability
{
    private const long CellSquaredM = GridResolve.CellSizeMm / 1000L * (GridResolve.CellSizeMm / 1000L);

    private readonly ColumnBase _column;
    private readonly VegetationCatalogue _catalogue;
    private readonly bool[][] _admits;
    private readonly long[] _toWaterSquared;

    public PlantViability(MapRelief relief, ColumnBase column, StaticWaterMap water, VegetationCatalogue catalogue)
    {
        Relief = relief;
        _column = column;
        _catalogue = catalogue;
        _admits = [.. catalogue.Species.Select(species => column.SubstrateIds
            .Select(id => species.Substrates.Contains(id, StringComparer.Ordinal))
            .ToArray())];
        _toWaterSquared = SquaredDistances.To(relief.SideCells, water.Channel.Concat(water.Pond));
    }

    public MapRelief Relief { get; }

    /// <summary>Whether the cell is a form meant for water, where no plant is placed.</summary>
    public bool IsWater(int cell) =>
        Relief.Forms[cell] is ValleyForm.Channel or ValleyForm.Pond or ValleyForm.PondConnection;

    /// <summary>From the centre of the cell to that of the nearest cell of the channel or the pond.</summary>
    public double WaterDistanceSquaredM(int cell) => _toWaterSquared[cell] * CellSquaredM;

    public bool IsViable(int cell, int species)
    {
        if (IsWater(cell) || !_admits[species][_column.TopLayer[cell]])
        {
            return false;
        }

        var kind = _catalogue.Species[species];
        var squared = WaterDistanceSquaredM(cell);
        return squared >= kind.MinWaterDistanceM * kind.MinWaterDistanceM
            && squared <= kind.MaxWaterDistanceM * kind.MaxWaterDistanceM;
    }
}

/// <summary>
/// The squared distance, in cells, from every cell centre to the nearest of some cells, in integers (Meijster's
/// two passes, linear in the cells of the map).
/// </summary>
internal static class SquaredDistances
{
    public static long[] To(int side, IEnumerable<int> sources)
    {
        // Farther than any two cells of the map.
        long none = 2L * side;
        var column = new long[side * side];
        Array.Fill(column, none);
        foreach (var cell in sources)
        {
            column[cell] = 0;
        }

        for (var cell = side; cell < column.Length; cell++)
        {
            column[cell] = Math.Min(column[cell], column[cell - side] + 1);
        }

        for (var cell = column.Length - side - 1; cell >= 0; cell--)
        {
            column[cell] = Math.Min(column[cell], column[cell + side] + 1);
        }

        var squared = new long[side * side];
        var (centres, starts) = (new int[side], new int[side]);
        for (var row = 0; row < side; row++)
        {
            Row(column.AsSpan(row * side, side), squared.AsSpan(row * side, side), centres, starts);
        }

        return squared;
    }

    // The lower envelope of one parabola per column of the row: "centres" are those that show, from the places
    // in "starts" on.
    private static void Row(ReadOnlySpan<long> down, Span<long> squared, int[] centres, int[] starts)
    {
        var last = 0;
        (centres[0], starts[0]) = (0, 0);
        for (var u = 1; u < down.Length; u++)
        {
            while (last >= 0 && At(down, starts[last], centres[last]) > At(down, starts[last], u))
            {
                last--;
            }

            if (last < 0)
            {
                (last, centres[0]) = (0, u);
                continue;
            }

            var i = centres[last];
            var from = 1 + ((((long)u * u) - ((long)i * i) + (down[u] * down[u]) - (down[i] * down[i])) / (2L * (u - i)));
            if (from < down.Length)
            {
                last++;
                (centres[last], starts[last]) = (u, (int)from);
            }
        }

        for (var u = down.Length - 1; u >= 0; u--)
        {
            squared[u] = At(down, u, centres[last]);
            if (u == starts[last])
            {
                last--;
            }
        }
    }

    private static long At(ReadOnlySpan<long> down, int x, int centre) =>
        ((long)(x - centre) * (x - centre)) + (down[centre] * down[centre]);
}
