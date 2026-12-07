using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Routing;

/// <summary>The inverse of the slope factor of Tobler's hiking function, in Q10 (ADR-0014 D2).</summary>
/// <remarks>Derived in memory when built: it is neither state nor data.</remarks>
public sealed class ToblerTable
{
    public const int MinSlopePermille = -1000;
    public const int MaxSlopePermille = 1000;

    // Tobler's (1993) empirical coefficients, universal constants (roads specification, F1): how fast the walking
    // speed decays with the slope, and the descent, 0.05, at which it is highest.
    private const double Decay = 3.5;
    private const int FastestDescentPermille = 50;
    private const double PermillePerUnit = 1000.0;

    private readonly int[] _inverseQ10 = new int[MaxSlopePermille - MinSlopePermille + 1];

    public ToblerTable()
    {
        for (var index = 0; index < _inverseQ10.Length; index++)
        {
            _inverseQ10[index] = Compute(index + MinSlopePermille);
        }
    }

    public int Count => _inverseQ10.Length;

    /// <summary>How many times longer than on the flat a step of this slope takes, positive uphill.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The slope is outside the table.</exception>
    public int InverseQ10(int slopePermille)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slopePermille, MinSlopePermille);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(slopePermille, MaxSlopePermille);

        return _inverseQ10[slopePermille - MinSlopePermille];
    }

    // 1 / f, with f = exp(-3.5 |s + 0.05|) / exp(-3.5 * 0.05), so that the flat is exactly neutral.
    private static int Compute(int slopePermille)
    {
        var excess = Math.Abs(slopePermille + FastestDescentPermille) - FastestDescentPermille;
        var inverse = DetMath.Exp(Decay * excess / PermillePerUnit);
        var rounded = Math.Round(StepCost.NeutralQ10 * inverse, MidpointRounding.AwayFromZero);

        return checked((int)DetMath.ToInt64Checked(rounded));
    }
}
