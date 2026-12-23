using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Geometry;

/// <summary>The band a stroke with a width covers, from its axis (ADR-0016 D4 and D5). Pure.</summary>
public static class StrokeBand
{
    /// <summary>One rectangle per chord of the axis, as wide as the stroke; chords of no length are skipped.
    /// </summary>
    public static IEnumerable<Mm2[]> Rectangles(ReadOnlyMemory<Mm2> axis, int widthMm)
    {
        var halfMm = widthMm / 2;
        var vertices = axis.ToArray();
        for (var i = 1; i < vertices.Length; i++)
        {
            var from = vertices[i - 1];
            var to = vertices[i];
            var length = (long)Exact.Root((UInt128)SquaredDistance(from, to));
            if (length == 0)
            {
                continue;
            }

            var x = (int)Exact.Rounded((Int128)((long)from.Z - to.Z) * halfMm, length);
            var z = (int)Exact.Rounded((Int128)((long)to.X - from.X) * halfMm, length);
            yield return
            [
                new(from.X + x, from.Z + z), new(to.X + x, to.Z + z),
                new(to.X - x, to.Z - z), new(from.X - x, from.Z - z),
            ];
        }
    }

    /// <summary>The rectangles and, at each bend, the triangle that closes its outer side.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A width that is not positive.</exception>
    public static Mm2[][] Polygons(ReadOnlyMemory<Mm2> axis, int widthMm) =>
        throw new NotImplementedException();

    /// <summary>The cells of the band, in ascending order and without repeats: what is dug and what is drawn.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A width that is not positive.</exception>
    public static CellIndex[] Cells(ReadOnlyMemory<Mm2> axis, int widthMm, GridShape shape) =>
        throw new NotImplementedException();

    private static long SquaredDistance(Mm2 first, Mm2 second)
    {
        var x = (long)first.X - second.X;
        var z = (long)first.Z - second.Z;

        return (x * x) + (z * z);
    }
}
