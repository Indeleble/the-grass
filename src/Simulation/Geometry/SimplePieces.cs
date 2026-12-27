using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>What a closed stroke covers by the even-odd rule, cut into simple rings. Pure.</summary>
public static class SimplePieces
{
    /// <summary>The rings.</summary>
    public static Mm2[][] Of(ReadOnlySpan<Mm2> polygon) => [];

    /// <summary>The area covered, in square millimetres.</summary>
    public static long AreaSquareMm(ReadOnlySpan<Mm2> polygon) => 0;
}
