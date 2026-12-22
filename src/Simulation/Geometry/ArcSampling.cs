using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>An arc cut at its middle: from its start to the middle, and from the middle to its end.</summary>
public readonly record struct ArcHalves(Mm2 Middle, Primitive First, Primitive Second);

/// <summary>The polyline of an arc, by successive halving (ADR-0016 D3).</summary>
/// <remarks>
/// An arc is its two ends and a signed sagitta, positive to the left of the way from start to end, with east
/// +X and south +Z. The polyline is derived: it is rebuilt when needed and never kept as state.
/// </remarks>
public static class ArcSampling
{
    // Technical value, not balance: it changes how smooth a curve looks, not the game (ADR-0016 D3). How far a
    // chord may stray from its arc, so also how far off it two chords may cut.
    internal const int ToleranceMm = 10;

    // Fixed point of the versines. 60 bits keep every product within Int128 for any pair of positions.
    private const int FractionBits = 60;

    /// <summary>Whether the sagitta is no longer than half the chord, the most an arc of a stroke may bend.</summary>
    public static bool FitsItsChord(Mm2 start, Mm2 end, int sagittaMm)
    {
        var (chordSquared, sagitta) = ChordSquaredAndSagitta(start, end, sagittaMm);

        return 4 * sagitta * sagitta <= chordSquared;
    }

    /// <summary>The fewest equal chords, a power of two, whose sagitta is within the tolerance.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The sagitta is longer than half the chord.</exception>
    public static int ChordCount(Mm2 start, Mm2 end, int sagittaMm)
    {
        if (!FitsItsChord(start, end, sagittaMm))
        {
            throw new ArgumentOutOfRangeException(
                nameof(sagittaMm), sagittaMm, "The sagitta cannot be longer than half the chord.");
        }

        var (chordSquared, sagitta) = ChordSquaredAndSagitta(start, end, sagittaMm);

        return sagittaMm == 0 ? 1 : 1 << Halvings(sagitta, chordSquared + (4 * sagitta * sagitta));
    }

    private static (Int128 ChordSquared, Int128 Sagitta) ChordSquaredAndSagitta(Mm2 start, Mm2 end, int sagittaMm)
    {
        Int128 dx = (long)end.X - start.X;
        Int128 dz = (long)end.Z - start.Z;

        return ((dx * dx) + (dz * dz), Int128.Abs(sagittaMm));
    }

    /// <summary>
    /// Writes the vertices from start to end and returns how many: <see cref="ChordCount"/> plus one.
    /// The same arc walked the other way gives the same vertices in reverse order.
    /// </summary>
    /// <exception cref="ArgumentException">The buffer is too small.</exception>
    public static int WriteVertices(Mm2 start, Mm2 end, int sagittaMm, Span<Mm2> vertices)
    {
        var count = ChordCount(start, end, sagittaMm) + 1;
        RequireRoom(vertices.Length, count, nameof(vertices));
        vertices[0] = start;
        vertices[count - 1] = end;

        var interior = vertices[1..(count - 1)];
        if (!interior.IsEmpty)
        {
            // Always computed from the lower end, so that both ways round to the very same millimetres.
            var reversed = (end.X, end.Z).CompareTo((start.X, start.Z)) < 0;
            var from = Point.Of(reversed ? end : start);
            var to = Point.Of(reversed ? start : end);
            var sagitta = reversed ? -(double)sagittaMm : sagittaMm;
            WriteInterior(from, to, Bend.Of(from.DistanceTo(to), sagitta), interior);

            if (reversed)
            {
                interior.Reverse();
            }
        }

        return count;
    }

    /// <summary>
    /// The arc cut at its middle: the middle on the grid and the sagitta of each half, rounded towards the line so
    /// that neither half is tighter than the minimum radius when the arc is not. The same arc walked the other way
    /// gives the same middle and the halves swapped and negated.
    /// </summary>
    public static ArcHalves Halve(Mm2 start, Mm2 end, int sagittaMm, int minRadiusMm)
    {
        // Always computed from the lower end, as the vertices are, so that both ways give the very same millimetres.
        var reversed = (end.X, end.Z).CompareTo((start.X, start.Z)) < 0;
        var (from, to) = reversed ? (end, start) : (start, end);
        var sagitta = reversed ? -sagittaMm : sagittaMm;
        var (fromPoint, toPoint) = (Point.Of(from), Point.Of(to));
        var bend = Bend.Of(fromPoint.DistanceTo(toPoint), sagitta);
        var middle = bend.Apex(fromPoint, toPoint).Rounded();
        var half = bend.Halved().Sagitta;
        var keepsTheRadius = ArcRadius.IsAtLeast(start, end, sagittaMm, minRadiusMm);
        var first = TowardsTheLine(from, middle, half, keepsTheRadius ? minRadiusMm : 0);
        var second = TowardsTheLine(middle, to, half, keepsTheRadius ? minRadiusMm : 0);

        return reversed ? new(middle, new(-second), new(-first)) : new(middle, new(first), new(second));
    }

    /// <summary>How many points <see cref="WritePointsAtSpacing"/> writes.</summary>
    public static int CountPointsAtSpacing(ReadOnlySpan<Mm2> polyline, int spacingMm) =>
        WalkAtSpacing(polyline, spacingMm, []);

    /// <summary>
    /// Writes the first vertex, a point at every whole spacing of accumulated length and the last vertex,
    /// which is not repeated when a step falls on it. Returns how many points were written.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The spacing is not positive.</exception>
    /// <exception cref="ArgumentException">Fewer than two vertices, or the buffer is too small.</exception>
    public static int WritePointsAtSpacing(ReadOnlySpan<Mm2> polyline, int spacingMm, Span<Mm2> points)
    {
        RequireRoom(points.Length, CountPointsAtSpacing(polyline, spacingMm), nameof(points));

        return WalkAtSpacing(polyline, spacingMm, points);
    }

    // The sagitta over the radius is the versine of the half angle, here 8 f^2 / (c^2 + 4 f^2), and the
    // versine that n halvings would bring down to the tolerance grows by v' = 2 v (2 - v) with each one.
    // Comparing both needs no root, so the number of chords is decided in integers.
    private static int Halvings(Int128 sagitta, Int128 chordAndFourSagittaSquared)
    {
        var two = Int128.One << (FractionBits + 1);
        var arc = ((8 * sagitta * sagitta) << FractionBits) / chordAndFourSagittaSquared;
        var covered = ((8 * sagitta * ToleranceMm) << FractionBits) / chordAndFourSagittaSquared;
        var halvings = 0;

        while (covered < arc)
        {
            covered = (covered * (two - covered)) >> (FractionBits - 1);
            halvings++;
        }

        return halvings;
    }

    // The sagitta of a half to the millimetre towards the line, and on towards it while the half, whose chord moved
    // with the middle to the grid, is tighter than the radius. The radius is decided in integers.
    private static int TowardsTheLine(Mm2 start, Mm2 end, double sagitta, int minRadiusMm)
    {
        var size = GeoRound.ToInt32(Math.Truncate(sagitta));
        var step = Math.Sign(size);
        while (size != 0 && !ArcRadius.IsAtLeast(start, end, size, minRadiusMm))
        {
            size -= step;
        }

        return size;
    }

    // Writes the vertices strictly between two ends: one less than the chords, which are a power of two.
    private static void WriteInterior(Point from, Point to, Bend bend, Span<Mm2> interior)
    {
        if (interior.IsEmpty)
        {
            return;
        }

        var middle = interior.Length / 2;
        var apex = bend.Apex(from, to);
        interior[middle] = apex.Rounded();

        var half = bend.Halved();
        WriteInterior(from, apex, half, interior[..middle]);
        WriteInterior(apex, to, half, interior[(middle + 1)..]);
    }

    // Counts the points and, when the buffer is not empty, writes them.
    private static int WalkAtSpacing(ReadOnlySpan<Mm2> polyline, int spacingMm, Span<Mm2> points)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spacingMm);
        if (polyline.Length < 2)
        {
            throw new ArgumentException("A polyline has at least two vertices.", nameof(polyline));
        }

        var count = 0;
        Add(points, ref count, polyline[0]);
        double travelled = 0;
        double target = spacingMm;

        for (var i = 1; i < polyline.Length; i++)
        {
            var from = Point.Of(polyline[i - 1]);
            var to = Point.Of(polyline[i]);
            var length = from.DistanceTo(to);
            var reachesEnd = polyline[i..].IndexOfAnyExcept(polyline[^1]) < 0;

            for (; target < travelled + length; target += spacingMm)
            {
                var point = from.Towards(to, (target - travelled) / length).Rounded();

                // A step of the last chord that rounds onto the end is the end, added once below.
                if (!reachesEnd || point != polyline[^1])
                {
                    Add(points, ref count, point);
                }
            }

            travelled += length;
        }

        Add(points, ref count, polyline[^1]);

        return count;
    }

    private static void Add(Span<Mm2> points, ref int count, Mm2 point)
    {
        if (!points.IsEmpty)
        {
            points[count] = point;
        }

        count++;
    }

    private static void RequireRoom(int length, int needed, string name)
    {
        if (length < needed)
        {
            throw new ArgumentException($"The buffer holds {length} points and {needed} are needed.", name);
        }
    }

    // A position between millimetres, only while a derived point is being computed.
    private readonly record struct Point(double X, double Z)
    {
        public static Point Of(Mm2 position) => new(position.X, position.Z);

        public double DistanceTo(Point other)
        {
            var dx = other.X - X;
            var dz = other.Z - Z;

            return DetMath.Sqrt((dx * dx) + (dz * dz));
        }

        public Point Towards(Point other, double fraction) =>
            new(X + ((other.X - X) * fraction), Z + ((other.Z - Z) * fraction));

        public Mm2 Rounded() => new(GeoRound.ToInt32(X), GeoRound.ToInt32(Z));
    }

    // The signed sagitta of an arc and the cosine of half its angle, which give those of its halves.
    private readonly record struct Bend(double Sagitta, double HalfAngleCosine)
    {
        public static Bend Of(double chord, double sagitta)
        {
            var fourSagittaSquared = 4 * sagitta * sagitta;

            return new(sagitta, 1 - (2 * fourSagittaSquared / ((chord * chord) + fourSagittaSquared)));
        }

        // The middle of the arc: from the middle of the chord, the sagitta to the left of the way.
        public Point Apex(Point from, Point to)
        {
            var scale = Sagitta / from.DistanceTo(to);

            return new(
                ((from.X + to.X) / 2) + ((to.Z - from.Z) * scale),
                ((from.Z + to.Z) / 2) - ((to.X - from.X) * scale));
        }

        public Bend Halved()
        {
            var cosine = DetMath.Sqrt((1 + HalfAngleCosine) / 2);

            return new(Sagitta / (2 + (2 * cosine)), cosine);
        }
    }
}
