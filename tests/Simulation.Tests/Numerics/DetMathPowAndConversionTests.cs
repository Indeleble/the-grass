using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathPowAndConversionTests
{
    // Domain of Log, inherited by the base of the real power.
    private const double LogMin = 1.0 / 4294967296.0; // 2^-32
    private const double LogMax = 22.18070977791825; // 32 ln 2

    // 2^63: the first double above the range of long. -2^63 is long.MinValue itself.
    private const double TwoToThe63 = 9223372036854775808.0;

    private const int MaxIntegerExponent = 64;

    // Technical tolerance of the test, the same as for exp and log (story 007).
    private const decimal RelativeTolerance = 1e-12m;

    private const int PowSampleSize = 48;

    private static readonly double[] IntegerBases = [-3.7, -1.0, -0.0, 0.0, 0.1, 1.0, 1.1, 1.0000000000000002, 2.5, 1000.3];

    [Fact]
    public void Pow_Sample_IsWithinRelativeToleranceOfReference()
    {
        // The huge exponent of base 1 does not fit in decimal; its result is exactly 1.
        foreach (var (x, y) in PowArguments().Where(p => Math.Abs(p.Exponent) < 1e20))
        {
            decimal expected = DecimalReference.Pow(x, y);
            decimal actual = DecimalReference.FromDouble(DetMath.Pow(x, y));

            Assert.True(
                Math.Abs((actual - expected) / expected) <= RelativeTolerance,
                $"{x:R} ^ {y:R}: expected {expected}, got {actual}");
        }
    }

    [Fact]
    public void Pow_RealExponent_IsExpOfExponentTimesLog()
    {
        foreach (var (x, y) in PowArguments())
        {
            Assert.Equal(
                DetMathVectors.Hex(DetMath.Exp(y * DetMath.Log(x))),
                DetMathVectors.Hex(DetMath.Pow(x, y)));
        }
    }

    [Fact]
    public void Pow_SmallIntegerExponent_MatchesTheProductWrittenByHand()
    {
        foreach (double x in IntegerBases)
        {
            AssertSameBits(1.0, DetMath.Pow(x, 0));
            AssertSameBits(x, DetMath.Pow(x, 1));
            AssertSameBits(x * x, DetMath.Pow(x, 2));
            AssertSameBits(x * x * x, DetMath.Pow(x, 3));
            AssertSameBits(x * x * x * x, DetMath.Pow(x, 4));
            AssertSameBits(x * x * x * x * x * x * x, DetMath.Pow(x, 7));
        }
    }

    [Fact]
    public void Pow_EveryIntegerExponent_MultipliesFromLeftToRight()
    {
        foreach (double x in IntegerBases)
        {
            double product = 1.0;
            for (int exponent = 0; exponent <= MaxIntegerExponent; exponent++)
            {
                AssertSameBits(product, DetMath.Pow(x, exponent));
                product *= x;
            }
        }
    }

    // Base ten squared is outside the domain of the real power (2 ln 10 > 2), not of the integer one.
    [Fact]
    public void Pow_IntegerExponent_IsNotBoundByTheDomainOfExp()
    {
        Assert.Equal(100.0, DetMath.Pow(10.0, 2));
        Assert.Equal(-8.0, DetMath.Pow(-2.0, 3));
    }

    [Theory]
    [InlineData(2.0, -1)]
    [InlineData(2.0, 65)]
    [InlineData(1.0, int.MaxValue)]
    [InlineData(2.0, int.MinValue)]
    [InlineData(double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 1)]
    [InlineData(double.NegativeInfinity, 2)]
    [InlineData(1e300, 2)]
    [InlineData(-1e300, 3)]
    public void Pow_IntegerArgumentOutsideDomain_Throws(double x, int exponent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Pow(x, exponent));
    }

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(-1.0, 2.0)]
    [InlineData(-8.0, 0.5)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(double.NegativeInfinity, 1.0)]
    [InlineData(double.PositiveInfinity, 0.0)]
    public void Pow_RealPowerOfBaseNotPositive_OrNotFinite_Throws(double x, double y)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Pow(x, y));
    }

    // Apart from the theory: xUnit counts -0.0 as a duplicate of 0.0.
    [Fact]
    public void Pow_RealPowerOfNegativeZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Pow(-0.0, 0.5));
    }

    // The base must be in the domain of Log, and exponent * ln(base) in the domain of Exp.
    [Theory]
    [InlineData(1e-10, 0.5)]
    [InlineData(23.0, 0.5)]
    [InlineData(10.0, 2.0)]
    [InlineData(0.5, 30.0)]
    [InlineData(2.0, double.NaN)]
    [InlineData(2.0, double.PositiveInfinity)]
    [InlineData(1.0, double.PositiveInfinity)]
    public void Pow_RealPowerOutsideDomain_Throws(double x, double y)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Pow(x, y));
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(1.0, 1.0)]
    [InlineData(4.0, 2.0)]
    [InlineData(2.0, 1.4142135623730951)]
    [InlineData(1e300, 1e150)]
    public void Sqrt_IsTheExactSquareRootOfIeee754(double x, double expected)
    {
        AssertSameBits(expected, DetMath.Sqrt(x));
    }

    [Theory]
    [InlineData(-double.Epsilon)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void Sqrt_ArgumentOutsideDomain_Throws(double x)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Sqrt(x));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(TwoToThe63)]
    [InlineData(-9223372036854777856.0)] // the double just below -2^63
    [InlineData(1e300)]
    [InlineData(-1e300)]
    public void ToInt64Checked_OutsideTheRangeOfLong_Throws(double x)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.ToInt64Checked(x));
    }

    [Theory]
    [InlineData(-TwoToThe63, long.MinValue)]
    [InlineData(9223372036854774784.0, 9223372036854774784L)] // the largest double below 2^63
    [InlineData(0.0, 0L)]
    [InlineData(0.9999999999999999, 0L)]
    [InlineData(-0.9999999999999999, 0L)]
    [InlineData(1.9, 1L)]
    [InlineData(-1.9, -1L)]
    [InlineData(2.5, 2L)]
    [InlineData(-3.0, -3L)]
    public void ToInt64Checked_InsideTheRangeOfLong_TruncatesTowardZero(double x, long expected)
    {
        Assert.Equal(expected, DetMath.ToInt64Checked(x));
    }

    [Fact]
    public void PowAndSqrt_FromSeveralThreads_GiveTheSameBitsAsFromOne()
    {
        var arguments = PowArguments().ToArray();

        DetMathVectors.AssertSameBitsFromSeveralThreads(p => DetMath.Pow(p.Base, p.Exponent), arguments);
        DetMathVectors.AssertSameBitsFromSeveralThreads(p => DetMath.Sqrt(p.Base), arguments);
        DetMathVectors.AssertSameBitsFromSeveralThreads(x => DetMath.Pow(x, MaxIntegerExponent / 2), IntegerBases);
    }

    // Edges of both domains and a fixed spread sample whose exponent * ln(base) covers the domain of Exp.
    private static IEnumerable<(double Base, double Exponent)> PowArguments()
    {
        (double, double)[] edges =
        [
            (LogMin, 0.0), (LogMin, 0.9), (LogMin, -0.09), (LogMax, 0.6), (LogMax, -6.4), (1.0, 1e300),
            (Math.BitIncrement(1.0), 0.5), (2.0, 0.5), (2.0, 2.0), (4.0, -0.5), (0.5, 28.0), (7.0, 1.0),
        ];
        var sample = Enumerable.Range(1, PowSampleSize).Select(i =>
        {
            double x = Math.ScaleB(1.0 + DetMathVectors.Spread(i), (i * 5 % 12) - 8);
            double product = -19.0 + (20.9 * DetMathVectors.Spread(i + PowSampleSize));

            return (x, product / DetMath.Log(x));
        });

        return edges.Concat(sample);
    }

    private static void AssertSameBits(double expected, double actual) =>
        Assert.Equal(DetMathVectors.Hex(expected), DetMathVectors.Hex(actual));
}
