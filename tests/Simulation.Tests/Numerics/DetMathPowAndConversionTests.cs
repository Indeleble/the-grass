using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathPowAndConversionTests
{
    // 2^63: the first double above the range of long. -2^63 is long.MinValue itself.
    private const double TwoToThe63 = 9223372036854775808.0;

    private const int MaxIntegerExponent = 64;

    // Technical tolerance of the test, the same as for exp and log (story 007).
    private const decimal RelativeTolerance = 1e-12m;

    private const int PowSampleSize = 48;
    private const int SqrtSampleSize = 24;

    private static readonly double[] IntegerBases = [-3.7, -1.0, -0.0, 0.0, 0.1, 1.0, 1.1, 1.0000000000000002, 2.5, 1000.3];

    [Fact]
    public void Pow_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(PowVectors(), DetMathGoldenVectors.Pow);
    }

    [Fact]
    public void Sqrt_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Sqrt, SqrtArguments()), DetMathGoldenVectors.Sqrt);
    }

    private static IEnumerable<string> PowVectors() => PowArguments().Select(
        p => $"{DetMathVectors.Hex(p.Base)}:{DetMathVectors.Hex(p.Exponent)}:{DetMathVectors.Hex(DetMath.Pow(p.Base, p.Exponent))}");

    // Edges of the domain, subnormals included, and a spread sample over many binary exponents.
    private static IEnumerable<double> SqrtArguments()
    {
        double[] edges =
        [
            -0.0, 0.0, double.Epsilon, 2.2250738585072014E-308, 0.25, Math.BitDecrement(1.0), 1.0,
            Math.BitIncrement(1.0), 2.0, 4.0, double.MaxValue,
        ];
        var sample = Enumerable.Range(1, SqrtSampleSize)
            .Select(i => Math.ScaleB(1.0 + DetMathVectors.Spread(i), (i * 83 % 2001) - 1000));

        return edges.Concat(sample);
    }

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
            DetMathVectors.AssertSameBits(DetMath.Exp(y * DetMath.Log(x)), DetMath.Pow(x, y));
        }
    }

    [Fact]
    public void Pow_SmallIntegerExponent_MatchesTheProductWrittenByHand()
    {
        foreach (double x in IntegerBases)
        {
            DetMathVectors.AssertSameBits(1.0, DetMath.Pow(x, 0));
            DetMathVectors.AssertSameBits(x, DetMath.Pow(x, 1));
            DetMathVectors.AssertSameBits(x * x, DetMath.Pow(x, 2));
            DetMathVectors.AssertSameBits(x * x * x, DetMath.Pow(x, 3));
            DetMathVectors.AssertSameBits(x * x * x * x, DetMath.Pow(x, 4));
            DetMathVectors.AssertSameBits(x * x * x * x * x * x * x, DetMath.Pow(x, 7));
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
                DetMathVectors.AssertSameBits(product, DetMath.Pow(x, exponent));
                product *= x;
            }
        }
    }

    // Base ten squared is outside the domain of the real power (2 ln 10 > 4), not of the integer one.
    [Fact]
    public void Pow_IntegerExponent_IsNotBoundByTheDomainOfExp()
    {
        Assert.Equal(100.0, DetMath.Pow(10.0, 2));
    }

    // A negative base has no logarithm: only the integer power takes it.
    [Fact]
    public void Pow_IntegerExponent_AcceptsANegativeBase()
    {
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
    [InlineData(1e-17, 0.5)]
    [InlineData(37.0, 0.5)]
    [InlineData(10.0, 2.0)]
    [InlineData(0.5, 54.0)]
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
        DetMathVectors.AssertSameBits(expected, DetMath.Sqrt(x));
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
    public void Pow_RealExponentFromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        DetMathVectors.AssertSameBitsFromSeveralThreads(p => DetMath.Pow(p.Base, p.Exponent), PowArguments().ToArray());
    }

    [Fact]
    public void Pow_IntegerExponentFromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        DetMathVectors.AssertSameBitsFromSeveralThreads(x => DetMath.Pow(x, MaxIntegerExponent / 2), IntegerBases);
    }

    [Fact]
    public void Sqrt_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        var arguments = PowArguments().Select(p => p.Base).ToArray();

        DetMathVectors.AssertSameBitsFromSeveralThreads(DetMath.Sqrt, arguments);
    }

    // Edges of both domains and a fixed spread sample whose exponent * ln(base) covers the domain of Exp.
    private static IEnumerable<(double Base, double Exponent)> PowArguments()
    {
        const double FirstLogMin = DetMathVectors.FirstLogMin;
        const double FirstLogMax = DetMathVectors.FirstLogMax;
        (double, double)[] edges =
        [
            (FirstLogMin, 0.0), (FirstLogMin, 0.9), (FirstLogMin, -0.09), (FirstLogMax, 0.6), (FirstLogMax, -6.4),
            (1.0, 1e300),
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
}
