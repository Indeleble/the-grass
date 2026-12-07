using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>One line or arc of a fitted curve; it starts where the previous one ends.</summary>
/// <param name="IsAdjusted">The arc asked for was tighter than the minimum radius and has been opened.</param>
public readonly record struct FittedPart(Mm2 End, Primitive Primitive, bool IsAdjusted);

/// <summary>What a curve mode gives: its parts in order, or no solution.</summary>
public readonly record struct CurveFit
{
    public static CurveFit NoSolution => default;

    public int Count => throw new NotImplementedException();

    public bool HasSolution => throw new NotImplementedException();

    public FittedPart this[int index] => throw new NotImplementedException();
}
