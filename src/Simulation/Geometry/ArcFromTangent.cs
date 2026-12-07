using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>The direction in which a curve has to leave its start.</summary>
/// <remarks>
/// An integer vector, so that every decision about it is exact (ADR-0016 D2). Only the tangent at the end of an
/// arc is irrational: it is rounded once, to one part in two thousand million.
/// </remarks>
public readonly record struct Tangent
{
    // Technical value: long enough for its length, a whole number, to be precise; short enough for the products.
    private const long ComponentLimit = 1L << 32;

    private readonly long _x;
    private readonly long _z;

    // Reduced and then doubled as far as it goes, so that the same direction is always the same value.
    private Tangent(Int128 x, Int128 z)
    {
        var divisor = GreatestCommonDivisor(Int128.Abs(x), Int128.Abs(z));
        x /= divisor;
        z /= divisor;

        while (Int128.Max(Int128.Abs(x), Int128.Abs(z)) >= ComponentLimit)
        {
            x = Exact.Rounded(x, 2);
            z = Exact.Rounded(z, 2);
        }

        while (Int128.Max(Int128.Abs(x), Int128.Abs(z)) < ComponentLimit / 2)
        {
            x *= 2;
            z *= 2;
        }

        _x = (long)x;
        _z = (long)z;
    }

    private UInt128 LengthSquared => (UInt128)(((Int128)_x * _x) + ((Int128)_z * _z));

    /// <summary>The way of the straight line from one point to the other.</summary>
    /// <exception cref="ArgumentException">Both are the same point.</exception>
    public static Tangent Along(Mm2 from, Mm2 to)
    {
        Predicates.RequireDirection(from, to, nameof(to));

        return new((long)to.X - from.X, (long)to.Z - from.Z);
    }

    /// <summary>The way a line or arc is going when it reaches its end.</summary>
    /// <exception cref="ArgumentException">Start and end are the same point.</exception>
    public static Tangent AtEndOf(Mm2 start, Mm2 end, int sagittaMm)
    {
        var chord = Along(start, end);
        if (sagittaMm == 0)
        {
            return chord;
        }

        var vector = SubMmVector.Between(start, end);
        Int128 dx = (long)end.X - start.X;
        Int128 dz = (long)end.Z - start.Z;
        Int128 sagitta = sagittaMm;

        // The chord turned by half the angle of the arc: its cosine and sine, both times c^2 + 4 f^2.
        var cosine = ((dx * dx) + (dz * dz) - (4 * sagitta * sagitta)) * SubMmVector.Unit;
        var sine = -4 * sagitta * vector.Length();

        return new((cosine * dx) + (sine * dz), (cosine * dz) - (sine * dx));
    }

    // How far a vector goes along the tangent, and how far to its left, both times the length of the tangent.
    internal Int128 Ahead(SubMmVector vector) => ((Int128)vector.X * _x) + ((Int128)vector.Z * _z);

    internal Int128 Left(SubMmVector vector) => ((Int128)vector.X * _z) - ((Int128)vector.Z * _x);

    /// <summary>Whether the vector ends closer than the tolerance to the line of the tangent, or on it.</summary>
    internal bool IsAlmostOnLine(SubMmVector vector, int toleranceMm)
    {
        var left = (UInt128)Int128.Abs(Left(vector));
        var tolerance = (UInt128)toleranceMm * SubMmVector.Unit;

        return left == 0
            || UInt256.Product(left, left).IsLessThan(UInt256.Product(tolerance * tolerance, LengthSquared));
    }

    /// <summary>Whether the arc that leaves along the tangent and spans the vector is under the radius.</summary>
    internal bool IsTighterThan(SubMmVector vector, int radiusMm)
    {
        // The radius is |v|^2 |t| / (2 |left|): squared and cross-multiplied, it needs no root.
        var chordSquared = vector.LengthSquared;
        var least = (UInt128)Int128.Abs(Left(vector)) * 2 * (UInt128)radiusMm * SubMmVector.Unit;

        return UInt256.Product(chordSquared, LengthSquared).Times(chordSquared)
            .IsLessThan(UInt256.Product(least, least));
    }

    internal Int128 Length() => Exact.Root(LengthSquared);

    private static Int128 GreatestCommonDivisor(Int128 first, Int128 second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return Int128.Max(first, 1);
    }
}

/// <summary>A vector in fractions of a millimetre, for the points of a curve that fall off the grid.</summary>
internal readonly record struct SubMmVector(long X, long Z)
{
    // Technical value: 1/1024 mm is far under what the grid can show.
    public const long Unit = 1 << 10;

    public UInt128 LengthSquared => (UInt128)(((Int128)X * X) + ((Int128)Z * Z));

    public static SubMmVector Between(Mm2 from, Mm2 to) =>
        new(((long)to.X - from.X) * Unit, ((long)to.Z - from.Z) * Unit);

    public static SubMmVector operator -(SubMmVector first, SubMmVector second) =>
        new(first.X - second.X, first.Z - second.Z);

    public long Length() => (long)Exact.Root(LengthSquared);
}

/// <summary>An arc as asked for, before the grid: how it leaves and the vector from its start to its end.</summary>
internal readonly record struct RequestedArc(Tangent Departure, SubMmVector Chord);

/// <summary>Puts a requested arc on the grid, opening it when it is tighter than the minimum radius.</summary>
internal static class ArcFromTangent
{
    // Technical value: an arc opened to exactly the minimum could round to just under it.
    private const int GridMarginMm = 1;

    // Technical value: fraction bits of the factor by which an arc grows.
    private const int ScaleBits = 30;

    /// <summary>
    /// The part that leaves the start and, unless the arc has to be opened, reaches the end asked for. Null
    /// when no arc on the grid meets the minimum radius.
    /// </summary>
    public static FittedPart? Fit(Mm2 start, Mm2 askedEnd, in RequestedArc arc, int minRadiusMm)
    {
        if (!arc.Departure.IsTighterThan(arc.Chord, minRadiusMm)
            && OnGrid(start, askedEnd, arc.Departure, minRadiusMm) is { } asAsked)
        {
            return asAsked;
        }

        return OnGrid(start, Opened(start, arc, minRadiusMm + GridMarginMm), arc.Departure, minRadiusMm)
            is { } opened
            ? opened with { IsAdjusted = true }
            : null;
    }

    // Same turn, larger radius: the chord grows in proportion. Never shrinks it.
    private static Mm2 Opened(Mm2 start, in RequestedArc arc, int radiusMm)
    {
        var scale = Int128.One << ScaleBits;
        if (arc.Departure.IsTighterThan(arc.Chord, radiusMm))
        {
            var left = (Int128.Abs(arc.Departure.Left(arc.Chord)) << ScaleBits) / arc.Departure.Length();
            scale = left * 2 * radiusMm * SubMmVector.Unit / (Int128)arc.Chord.LengthSquared;
        }

        var unit = (Int128)SubMmVector.Unit << ScaleBits;

        return new Mm2(
            Exact.ToGrid(Exact.Rounded((start.X * unit) + (arc.Chord.X * scale), unit)),
            Exact.ToGrid(Exact.Rounded((start.Z * unit) + (arc.Chord.Z * scale), unit)));
    }

    // From the middle of the chord to the middle of the arc, positive to the left of the chord, towards zero.
    // Arcs of up to half a turn: a chord that the grid leaves just behind gets that of half a turn.
    private static int Sagitta(Tangent departure, SubMmVector vector)
    {
        var left = departure.Left(vector);
        if (left == 0)
        {
            return 0;
        }

        Int128 chord = vector.Length();
        var reach = (chord * departure.Length()) + Int128.Max(0, departure.Ahead(vector));
        var sagitta = Exact.ToGrid(-chord * left / (2 * SubMmVector.Unit * reach));

        // The roots are rounded down: at half a turn that can leave it a millimetre over half the chord.
        var fourSagittaSquared = 4 * (Int128)sagitta * sagitta * SubMmVector.Unit * SubMmVector.Unit;

        return (UInt128)fourSagittaSquared > vector.LengthSquared ? sagitta - Math.Sign(sagitta) : sagitta;
    }

    private static FittedPart? OnGrid(Mm2 start, Mm2 end, Tangent departure, int minRadiusMm)
    {
        // Towards zero: a flatter arc never has a smaller radius.
        var sagitta = Sagitta(departure, SubMmVector.Between(start, end));

        // The rounded end can leave a shallow arc just under the minimum: a millimetre flatter settles it.
        if (!ArcRadius.IsAtLeast(start, end, sagitta, minRadiusMm))
        {
            sagitta -= Math.Sign(sagitta);
        }

        if (!ArcRadius.IsAtLeast(start, end, sagitta, minRadiusMm))
        {
            return null;
        }

        // Called for its check alone: the limit of half the chord is written only there.
        _ = ArcSampling.ChordCount(start, end, sagitta);

        return new FittedPart(end, new Primitive(sagitta), false);
    }
}

/// <summary>The integer operations of the curves that round: no result depends on floating point.</summary>
internal static class Exact
{
    /// <summary>The quotient to the nearest integer, ties away from zero, as <see cref="GeoRound"/>.</summary>
    public static Int128 Rounded(Int128 dividend, Int128 divisor)
    {
        var (quotient, remainder) = Int128.DivRem(dividend, divisor);

        return Int128.Abs(remainder) * 2 >= Int128.Abs(divisor)
            ? quotient + (Int128.Sign(dividend) * Int128.Sign(divisor))
            : quotient;
    }

    /// <summary>The way back to the grid: a conversion from <see cref="Int128"/> alone would wrap round.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value does not fit in an int.</exception>
    public static int ToGrid(Int128 value)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, int.MinValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, int.MaxValue);

        return (int)value;
    }

    /// <summary>The square root rounded down, of values under 2^100.</summary>
    public static Int128 Root(UInt128 value)
    {
        // The floating point root is only a first guess, which the integers settle.
        var root = (UInt128)DetMath.Sqrt((double)value);
        while (root * root > value)
        {
            root--;
        }

        while ((root + 1) * (root + 1) <= value)
        {
            root++;
        }

        return (Int128)root;
    }
}

/// <summary>A product too wide for <see cref="UInt128"/>, only to be compared. It does not allocate.</summary>
internal readonly record struct UInt256(UInt128 High, UInt128 Low)
{
    public static UInt256 Product(UInt128 first, UInt128 second)
    {
        var (firstHigh, firstLow) = ((ulong)(first >> 64), (ulong)first);
        var (secondHigh, secondLow) = ((ulong)(second >> 64), (ulong)second);

        var low = (UInt128)firstLow * secondLow;
        var crossed = (UInt128)firstLow * secondHigh;
        var other = (UInt128)firstHigh * secondLow;
        var middle = (low >> 64) + (ulong)crossed + (ulong)other;

        return new(
            ((UInt128)firstHigh * secondHigh) + (crossed >> 64) + (other >> 64) + (middle >> 64),
            (middle << 64) | (ulong)low);
    }

    /// <summary>This times a factor, when the result still fits in 256 bits.</summary>
    public UInt256 Times(UInt128 factor)
    {
        var low = Product(Low, factor);

        return new(low.High + (High * factor), low.Low);
    }

    public bool IsLessThan(UInt256 other) => High < other.High || (High == other.High && Low < other.Low);
}
