using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Geometry;

/// <summary>The band a stroke with a width covers, from its axis (ADR-0016 D4 and D5). Pure.</summary>
public static class StrokeBand
{
    /// <summary>One rectangle per chord of the axis, as wide as the stroke; chords of no length are skipped.
    /// </summary>
    public static IEnumerable<Mm2[]> Rectangles(ReadOnlyMemory<Mm2> axis, int widthMm) =>
        ChordsOf(axis, widthMm / 2).Select(chord => chord.Rectangle());

    /// <summary>The rectangles and, at each bend, the triangle that closes its outer side.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A width that is not positive.</exception>
    public static Mm2[][] Polygons(ReadOnlyMemory<Mm2> axis, int widthMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthMm);
        var chords = ChordsOf(axis, widthMm / 2).ToArray();
        var polygons = chords.Select(chord => chord.Rectangle()).ToList();
        for (var i = 1; i < chords.Length; i++)
        {
            if (chords[i - 1].BevelTo(chords[i]) is { } bevel)
            {
                polygons.Add(bevel);
            }
        }

        return [.. polygons];
    }

    /// <summary>The outline of the band.</summary>
    public static Mm2[][] Outline(ReadOnlyMemory<Mm2> axis, int widthMm) => [];

    /// <summary>The cells of the band, in ascending order and without repeats: what is dug and what is drawn.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A width that is not positive.</exception>
    public static CellIndex[] Cells(ReadOnlyMemory<Mm2> axis, int widthMm, GridShape shape)
    {
        var polygons = Polygons(axis, widthMm);
        if (polygons.Length == 0)
        {
            return [];
        }

        var runs = PathFootprint.Cells(polygons, [axis.ToArray()], shape.WidthCells, shape.HeightCells);

        return
        [
            .. runs.SelectMany(run => Enumerable.Range(run.FirstX, run.LastX - run.FirstX + 1)
                .Select(column => shape.IndexOf(new GridCell(column, run.Row)))),
        ];
    }

    private static IEnumerable<Chord> ChordsOf(ReadOnlyMemory<Mm2> axis, int halfMm)
    {
        var vertices = axis.ToArray();
        for (var i = 1; i < vertices.Length; i++)
        {
            var from = vertices[i - 1];
            var to = vertices[i];
            var length = (long)Exact.Root((UInt128)SquaredDistance(from, to));
            if (length > 0)
            {
                yield return new Chord(
                    from,
                    to,
                    (int)Exact.Rounded((Int128)((long)from.Z - to.Z) * halfMm, length),
                    (int)Exact.Rounded((Int128)((long)to.X - from.X) * halfMm, length));
            }
        }
    }

    private static long SquaredDistance(Mm2 first, Mm2 second)
    {
        var x = (long)first.X - second.X;
        var z = (long)first.Z - second.Z;

        return (x * x) + (z * z);
    }

    // A chord of the axis with its half-width offset (X, Z) towards its left side.
    private readonly record struct Chord(Mm2 From, Mm2 To, int X, int Z)
    {
        public Mm2[] Rectangle() =>
        [
            new(From.X + X, From.Z + Z), new(To.X + X, To.Z + Z),
            new(To.X - X, To.Z - Z), new(From.X - X, From.Z - Z),
        ];

        // The triangle between the vertex of the bend and the outer corners of both rectangles; null if the
        // two chords are parallel, where the rectangles already meet.
        public Mm2[]? BevelTo(Chord next)
        {
            var turn = ((long)(To.X - From.X) * (next.To.Z - next.From.Z))
                - ((long)(To.Z - From.Z) * (next.To.X - next.From.X));
            if (turn == 0)
            {
                return null;
            }

            // Turning to the left, the outer side is the right one, and the other way round.
            var side = turn > 0 ? -1 : 1;

            return [To, new(To.X + (side * X), To.Z + (side * Z)), new(next.From.X + (side * next.X), next.From.Z + (side * next.Z))];
        }
    }
}
