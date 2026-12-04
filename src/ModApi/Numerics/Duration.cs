using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact span of world time or work (ADR-0004).</summary>
public readonly record struct Duration(long Milliseconds)
{
    public static Duration operator +(Duration left, Duration right) => throw new NotImplementedException();

    public static Duration operator -(Duration left, Duration right) => throw new NotImplementedException();

    public static bool operator <(Duration left, Duration right) => throw new NotImplementedException();

    public static bool operator >(Duration left, Duration right) => throw new NotImplementedException();

    public static bool operator <=(Duration left, Duration right) => throw new NotImplementedException();

    public static bool operator >=(Duration left, Duration right) => throw new NotImplementedException();
}
