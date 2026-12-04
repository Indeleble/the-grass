using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact span of world time or work (ADR-0004).</summary>
public readonly record struct Duration(long Milliseconds) : IComparable<Duration>
{
    public int CompareTo(Duration other) => Milliseconds.CompareTo(other.Milliseconds);

    public static Duration operator +(Duration left, Duration right) =>
        new(checked(left.Milliseconds + right.Milliseconds));

    public static Duration operator -(Duration left, Duration right) =>
        new(checked(left.Milliseconds - right.Milliseconds));

    public static bool operator <(Duration left, Duration right) => left.Milliseconds < right.Milliseconds;

    public static bool operator >(Duration left, Duration right) => left.Milliseconds > right.Milliseconds;

    public static bool operator <=(Duration left, Duration right) => left.Milliseconds <= right.Milliseconds;

    public static bool operator >=(Duration left, Duration right) => left.Milliseconds >= right.Milliseconds;
}
