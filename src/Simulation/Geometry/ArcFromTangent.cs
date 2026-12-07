using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The direction in which a curve has to leave its start.</summary>
public readonly record struct Tangent
{
    /// <summary>The way of the straight line from one point to the other.</summary>
    public static Tangent Along(Mm2 from, Mm2 to) => throw new NotImplementedException();

    /// <summary>The way a line or arc is going when it reaches its end.</summary>
    public static Tangent AtEndOf(Mm2 start, Mm2 end, int sagittaMm) => throw new NotImplementedException();
}
