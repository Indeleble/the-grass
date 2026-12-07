using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>One line or arc of a fitted curve; it starts where the previous one ends.</summary>
/// <param name="IsAdjusted">The arc asked for was tighter than the minimum radius and has been opened.</param>
public readonly record struct FittedPart(Mm2 End, Primitive Primitive, bool IsAdjusted);

/// <summary>What a curve mode gives: its parts in order, or no solution.</summary>
/// <remarks>A value with room for two parts, the most any mode needs, so that the ghost does not allocate.</remarks>
public readonly record struct CurveFit
{
    private readonly FittedPart _first;
    private readonly FittedPart _second;

    private CurveFit(FittedPart first, FittedPart second, int count)
    {
        _first = first;
        _second = second;
        Count = count;
    }

    public static CurveFit NoSolution => default;

    public int Count { get; }

    public bool HasSolution => Count > 0;

    /// <exception cref="ArgumentOutOfRangeException">There is no part at the index.</exception>
    public FittedPart this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);

            return index == 0 ? _first : _second;
        }
    }

    internal CurveFit Followed(FittedPart part) =>
        Count == 0 ? new(part, default, 1) : new(_first, part, 2);
}
