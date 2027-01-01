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

    /// <summary>
    /// The band of <see cref="Polygons"/> as it is drawn: one simple ring with the two outer corners and one inner
    /// vertex at each bend. The cross product of the ring is positive, the turn the drawing takes for its pieces: seen
    /// on the map, where south is +Z, it goes clockwise. Where one ring cannot be simple (an inner vertex that does not
    /// fit, a loop, two arms closer than the width), the polygons themselves, one ring each, which may overlap. All of
    /// it cut to the map of <paramref name="shape"/>, and without the pieces too thin to be drawn.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A width that is not positive.</exception>
    public static Mm2[][] Outline(ReadOnlyMemory<Mm2> axis, int widthMm, GridShape shape)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthMm);
        var chords = ChordsOf(WithoutStraightVertices(axis), widthMm / 2).ToArray();
        if (chords.Length == 0)
        {
            return [];
        }

        var halfMm = widthMm / 2;
        if (SingleRingOf(chords, halfMm) is { } ring)
        {
            var cut = WithinMap(ring, shape);
            if (cut.Length == 0 || IsSimple(cut))
            {
                return Drawable([cut], halfMm);
            }
        }

        return Drawable(Polygons(axis, widthMm).Select(polygon => WithinMap(TurnedPositive(polygon), shape)), halfMm);
    }

    /// <summary>The cells of the band, in ascending order and without repeats: what is dug.</summary>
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

    // Without the slivers: the drawing splits long edges and rounds each point to the millimetre, so two sides closer
    // than this end up on each other and the piece cannot be cut into triangles. What they cover cannot be seen.
    private static Mm2[][] Drawable(IEnumerable<Mm2[]> rings, int halfMm)
    {
        // Technical values: twice the rounding, plus what it adds with each split of a side as long as the half width.
        var thinMm = 2 + (halfMm / 500);

        return [.. rings.Where(ring => ring.Length > 2 && DoubleArea(ring) > (Int128)thinMm * LongestSide(ring))];
    }

    private static long LongestSide(Mm2[] ring) => (long)Exact.Root((UInt128)Enumerable.Range(0, ring.Length)
        .Max(i => SquaredDistance(ring[i], ring[(i + 1) % ring.Length])));

    // The part of the ring on the map, side by side of it (Sutherland-Hodgman). Of a concave ring it may leave edges
    // lying over each other: the caller checks it is still simple.
    private static Mm2[] WithinMap(Mm2[] ring, GridShape shape)
    {
        var (east, south) = (shape.WidthCells * GridResolve.CellSizeMm, shape.HeightCells * GridResolve.CellSizeMm);
        var cut = KeptSide(ring, point => point.X, 0, 1);
        cut = KeptSide(cut, point => point.X, east, -1);
        cut = KeptSide(cut, point => point.Z, 0, 1);

        return KeptSide(cut, point => point.Z, south, -1);
    }

    // What is on the side of the line at `limit` that `sign` points to, the line included.
    private static Mm2[] KeptSide(Mm2[] ring, Func<Mm2, int> coordinate, int limit, int sign)
    {
        var kept = new List<Mm2>(ring.Length + 4);
        for (var i = 0; i < ring.Length; i++)
        {
            var (from, to) = (ring[i], ring[(i + 1) % ring.Length]);
            var (fromPast, toPast) = (sign * ((long)coordinate(from) - limit), sign * ((long)coordinate(to) - limit));
            if (fromPast >= 0)
            {
                AddNew(kept, from);
            }

            if ((fromPast < 0 && toPast > 0) || (fromPast > 0 && toPast < 0))
            {
                var (part, whole) = (Math.Abs(fromPast), Math.Abs(toPast - fromPast));
                AddNew(kept, new Mm2(
                    from.X + (int)Exact.Rounded((Int128)((long)to.X - from.X) * part, whole),
                    from.Z + (int)Exact.Rounded((Int128)((long)to.Z - from.Z) * part, whole)));
            }
        }

        if (kept.Count > 1 && kept[^1] == kept[0])
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return [.. kept];
    }

    private static void AddNew(List<Mm2> ring, Mm2 point)
    {
        if (ring.Count == 0 || ring[^1] != point)
        {
            ring.Add(point);
        }
    }

    // Without the repeated vertices and those where the axis goes straight on, which bend nothing.
    private static Mm2[] WithoutStraightVertices(ReadOnlyMemory<Mm2> axis)
    {
        var kept = new List<Mm2>(axis.Length);
        foreach (var vertex in axis.Span)
        {
            if (kept.Count > 0 && kept[^1] == vertex)
            {
                continue;
            }

            if (kept.Count > 1 && Predicates.Orientation(kept[^2], kept[^1], vertex) == 0
                && Predicates.Dot(kept[^1], kept[^2], vertex) < 0)
            {
                kept.RemoveAt(kept.Count - 1);
            }

            kept.Add(vertex);
        }

        return [.. kept];
    }

    // One side of the band from the start to the end and the other one back; null if it is not a simple ring.
    private static Mm2[]? SingleRingOf(Chord[] chords, int halfMm)
    {
        var sides = new Sides(chords[0]);
        for (var i = 1; i < chords.Length; i++)
        {
            if (!sides.TryBend(chords[i - 1], chords[i], halfMm))
            {
                return null;
            }
        }

        var ring = sides.Closed(chords[^1]);
        return IsSimple(ring) ? ring : null;
    }

    // Where the inner edges of two chords meet; null if the rounding leaves them without a meeting point.
    private static Mm2? InnerVertex(Chord before, Chord after, int side, int halfMm)
    {
        var bend = before.To;
        var dot = ((long)before.X * after.X) + ((long)before.Z * after.Z);
        if (dot > 0)
        {
            // Under a right angle, the mitre from the two offsets: two nearly parallel edges have no usable
            // crossing once their ends are rounded to the millimetre.
            var square = (long)halfMm * halfMm;
            return new Mm2(
                bend.X + (side * (int)Exact.Rounded((Int128)(before.X + after.X) * square, square + dot)),
                bend.Z + (side * (int)Exact.Rounded((Int128)(before.Z + after.Z) * square, square + dot)));
        }

        var turn = before.Turn(after);
        var (dx, dz) = ((long)after.To.X - after.From.X, (long)after.To.Z - after.From.Z);
        var along = (((Int128)side * (after.X - before.X)) * dz) - (((Int128)side * (after.Z - before.Z)) * dx);
        var x = bend.X + (side * before.X) + Exact.Rounded(along * ((long)before.To.X - before.From.X), turn);
        var z = bend.Z + (side * before.Z) + Exact.Rounded(along * ((long)before.To.Z - before.From.Z), turn);

        // A turn so close to half a circle throws the crossing far off the map: it fits no chord.
        return Int128.Abs(x) > int.MaxValue || Int128.Abs(z) > int.MaxValue ? null : new Mm2((int)x, (int)z);
    }

    // The inner vertex lies along both chords, and each chord reaches as far as the inner corner of the other one:
    // short of that, the rectangle of the other one sticks out of the ring.
    private static bool Fits(Chord before, Chord after, int side, Mm2 vertex)
    {
        var onAfter = after.Along(vertex);

        // Technical value: at a bend of next to nothing the rounding leaves the vertex this far behind the start of
        // the chord that leaves it, in millimetres.
        const int RoundingMm = 2;
        var behind = RoundingMm * (Int128)Exact.Root((UInt128)after.SquaredLength);

        return before.Along(vertex) >= 0 && onAfter >= -behind && onAfter <= after.SquaredLength
            && after.Along(before.At(before.To, side)) <= after.SquaredLength
            && before.Along(after.At(after.From, side)) >= 0;
    }

    // Both corners, or one where the rounding leaves them as good as together.
    private static void AddOuter(List<Mm2> side, Mm2 first, Mm2 second)
    {
        // Technical value: the most the rounding of two offsets can set them apart, in millimetres.
        const int RoundingMm = 2;
        var together = Math.Abs(first.X - second.X) <= RoundingMm && Math.Abs(first.Z - second.Z) <= RoundingMm;
        side.Add(first);
        if (!together)
        {
            side.Add(second);
        }
    }

    private static bool IsSimple(Mm2[] ring) =>
        ring.Distinct().Count() == ring.Length
        && JunctionOverlap.AreClear(ring, [.. Enumerable.Range(0, ring.Length).Select(i => (i, (i + 1) % ring.Length))]);

    private static Mm2[] TurnedPositive(Mm2[] polygon) =>
        DoubleArea(polygon) < 0 ? [.. Enumerable.Reverse(polygon)] : polygon;

    // Twice the area, positive for a ring turned as the pieces of the drawing are: clockwise on the map.
    internal static long DoubleArea(Mm2[] polygon) =>
        Enumerable.Range(0, polygon.Length)
            .Sum(i => Predicates.Cross(default, polygon[i], polygon[(i + 1) % polygon.Length]));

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

    // The two sides of a single ring as the bends are walked: `plus` to the right of the travel, `minus` to the left.
    private sealed class Sides(Chord first)
    {
        private readonly List<Mm2> _minus = [first.At(first.From, -1)];
        private readonly List<Mm2> _plus = [first.At(first.From, 1)];

        // How far the inner vertex of the last bend took up its side of the chord that leaves it.
        private int _takenSide;
        private Int128 _taken;

        // False where the bend leaves no room for one inner vertex.
        public bool TryBend(Chord before, Chord after, int halfMm)
        {
            var turn = before.Turn(after);
            if (turn == 0)
            {
                return false; // The axis turns back on itself: straight vertices are already gone.
            }

            // Turning to the right, the inner side is the right one, and the other way round.
            var inner = turn > 0 ? 1 : -1;
            if (InnerVertex(before, after, inner, halfMm) is not { } vertex
                || !Fits(before, after, inner, vertex)
                || (_takenSide == inner && before.Along(vertex) < _taken))
            {
                return false;
            }

            (_takenSide, _taken) = (inner, after.Along(vertex));
            var (innerSide, outerSide) = inner > 0 ? (_plus, _minus) : (_minus, _plus);
            innerSide.Add(vertex);
            AddOuter(outerSide, before.At(before.To, -inner), after.At(after.From, -inner));
            return true;
        }

        public Mm2[] Closed(Chord last) =>
            [.. _minus, last.At(last.To, -1), last.At(last.To, 1), .. Enumerable.Reverse(_plus)];
    }

    // A chord of the axis with its half-width offset (X, Z) towards the right of the travel, as seen on the map.
    private readonly record struct Chord(Mm2 From, Mm2 To, int X, int Z)
    {
        public long SquaredLength => SquaredDistance(From, To);

        // The point moved by the half width to the right of the travel (+1) or to its left (-1).
        public Mm2 At(Mm2 point, int side) => new(point.X + (side * X), point.Z + (side * Z));

        // The cross product of the two directions: positive turning to the right on the map, 0 when they are parallel.
        public long Turn(Chord next) =>
            ((long)(To.X - From.X) * (next.To.Z - next.From.Z)) - ((long)(To.Z - From.Z) * (next.To.X - next.From.X));

        // How far along the chord the point projects, in units of its squared length: 0 at From.
        public Int128 Along(Mm2 point) =>
            (((Int128)point.X - From.X) * ((long)To.X - From.X)) + (((Int128)point.Z - From.Z) * ((long)To.Z - From.Z));

        public Mm2[] Rectangle() => [At(From, 1), At(To, 1), At(To, -1), At(From, -1)];

        // The triangle between the vertex of the bend and the outer corners of both rectangles; null if the
        // two chords are parallel, where the rectangles already meet.
        public Mm2[]? BevelTo(Chord next)
        {
            var turn = Turn(next);
            if (turn == 0)
            {
                return null;
            }

            // Turning to the right, the outer side is the left one, and the other way round.
            var side = turn > 0 ? -1 : 1;

            return [To, At(To, side), next.At(next.From, side)];
        }
    }
}
