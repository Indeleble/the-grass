using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The two integer tables of the exponential soil bucket (hydrology rule 17, ADR-0013 D5):
/// phi(x) = (1 - e^-x) / x and psi(x) = (x - 1 + e^-x) / x^2, in Q16, read by linear interpolation.
/// </summary>
/// <remarks>Derived in memory when built from <see cref="DetMath"/>: it is neither state nor data.</remarks>
public sealed class BucketTables
{
    private const int Q16 = 16;
    private const int StepBits = 8;
    private const int FractionBits = Q16 - StepBits;
    private const long FractionMask = (1L << FractionBits) - 1;
    private const long Unit = 1L << Q16;
    private const long BeyondTableX = 16L << Q16;

    // Both the step of the table, 2^-8, and its range, [0, 16), are the technical form of ADR-0013 D5.
    private const int TableSteps = 16 << StepBits;

    private readonly int[] _phiQ16 = new int[EntryCount];
    private readonly int[] _psiQ16 = new int[EntryCount];

    public BucketTables()
    {
        for (var entry = 0; entry < EntryCount; entry++)
        {
            var x = (double)entry / (1 << StepBits);
            _phiQ16[entry] = ToQ16(Phi(x));
            _psiQ16[entry] = ToQ16(Psi(x));
        }
    }

    /// <summary>Entries of each table: the end of the range is kept so the last step can interpolate.</summary>
    public static int EntryCount => TableSteps + 1;

    /// <summary>phi(x) for x in Q16.</summary>
    /// <exception cref="ArgumentOutOfRangeException">x is negative.</exception>
    public long PhiQ16(long xQ16)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(xQ16);

        return xQ16 < BeyondTableX ? Interpolate(_phiQ16, xQ16) : InverseQ16(xQ16);
    }

    /// <summary>psi(x) for x in Q16.</summary>
    /// <exception cref="ArgumentOutOfRangeException">x is negative.</exception>
    public long PsiQ16(long xQ16)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(xQ16);

        return xQ16 < BeyondTableX ? Interpolate(_psiQ16, xQ16) : (InverseQ16(xQ16) * (xQ16 - Unit)) / xQ16;
    }

    private static double Phi(double x) => x == 0 ? 1.0 : (1.0 - DetMath.Exp(-x)) / x;

    private static double Psi(double x) => x == 0 ? 0.5 : (x - 1.0 + DetMath.Exp(-x)) / (x * x);

    private static int ToQ16(double value) =>
        checked((int)DetMath.ToInt64Checked(Math.Round(value * Unit, MidpointRounding.AwayFromZero)));

    private static long Interpolate(int[] table, long xQ16)
    {
        var index = (int)(xQ16 >> FractionBits);
        var fraction = xQ16 & FractionMask;
        var low = table[index];

        return low + (((table[index + 1] - (long)low) * fraction) >> FractionBits);
    }

    // 1 / x in Q16, rounded to nearest. Past the table, e^-x is below the error bound, so phi is 1/x
    // and psi is (x - 1) / x^2.
    private static long InverseQ16(long xQ16) => ((Unit * Unit) + (xQ16 / 2)) / xQ16;
}
