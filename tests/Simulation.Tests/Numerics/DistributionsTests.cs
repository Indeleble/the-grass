using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DistributionsTests
{
    private const double TwoTo52 = 4503599627370496.0;
    private const double TwoToMinus53 = 1.0 / 9007199254740992.0;
    private const double TwoPi = 6.28318530717958647693;

    // Absolute error required by CA-N009-2 and CA-N009-3 (ADR-0004, validation criterion 4).
    private const double Tolerance = 1e-6;

    private const int SampleSize = 64;

    // Fixed odd multiplier (2^64 / golden ratio): well spread 64-bit patterns without any source of randomness.
    private const ulong BitSpread = 0x9E3779B97F4A7C15;

    private static readonly (double Scale, double Shape)[] WeibullParameters =
        [(4.5, 2.0), (1.0, 1.0), (15.0, 1.0), (15.0, 4.0), (0.25, 3.7), (6.0, 1.5), (2.0, 1e6)];

    private static readonly (double Min, double Max)[] Rings =
        [(30.0, 250.0), (0.0, 1.0), (0.0, 2000.0), (1999.0, 2000.0), (0.1, 0.3)];

    [Theory]
    [InlineData(0UL, 0.0)]
    [InlineData(2047UL, 0.0)]
    [InlineData(2048UL, TwoToMinus53)]
    [InlineData(0x8000000000000000UL, 0.5)]
    [InlineData(ulong.MaxValue, 1.0 - TwoToMinus53)]
    public void Unit_IsTheHigh53BitsTimesTwoToMinus53(ulong bits, double expected)
    {
        Assert.Equal(expected, Distributions.Unit(bits));
    }

    [Theory]
    [InlineData(0UL, TwoToMinus53)]
    [InlineData(4095UL, TwoToMinus53)]
    [InlineData(4096UL, 3.0 * TwoToMinus53)]
    [InlineData(0x8000000000000000UL, 0.5 + TwoToMinus53)]
    [InlineData(ulong.MaxValue, 1.0 - TwoToMinus53)]
    public void OpenUnit_IsTheOddMultipleOfTwoToMinus53(ulong bits, double expected)
    {
        Assert.Equal(expected, Distributions.OpenUnit(bits));
    }

    [Fact]
    public void UnitAndOpenUnit_OverTheSample_StayInTheirIntervals()
    {
        foreach (ulong bits in SampleBits())
        {
            Assert.InRange(Distributions.Unit(bits), 0.0, 1.0 - TwoToMinus53);
            Assert.InRange(Distributions.OpenUnit(bits), TwoToMinus53, 1.0 - TwoToMinus53);
        }
    }

    [Fact]
    public void StandardNormal_ReferenceQuantiles_AreWithinAbsoluteTolerance()
    {
        foreach (var (probability, value) in NormalReference.Quantiles)
        {
            double actual = Distributions.StandardNormal(BitsNear(probability));

            Assert.True(Math.Abs(actual - value) <= Tolerance, $"p = {probability:R}: expected {value:R}, got {actual:R}");
        }
    }

    // The true quantile lies within the tolerance of z exactly when the distribution function brackets u there.
    [Fact]
    public void StandardNormal_SampleTailsAndPieceChanges_AreWithinAbsoluteTolerance()
    {
        foreach (ulong bits in NormalBits())
        {
            double z = Distributions.StandardNormal(bits);
            decimal u = ((2m * (bits >> 12)) + 1m) / 9007199254740992m;

            Assert.True(
                NormalReference.Cdf(z - Tolerance) <= u && u <= NormalReference.Cdf(z + Tolerance),
                $"bits {bits:X16}: {z:R} is further than the tolerance from the quantile of {u}");
        }
    }

    [Fact]
    public void StandardNormal_OverTheOrderedSample_NeverDecreases()
    {
        double[] values = NormalBits().Distinct().Order().Select(Distributions.StandardNormal).ToArray();

        Assert.All(values.Zip(values.Skip(1)), pair => Assert.True(pair.First <= pair.Second, $"{pair}"));
    }

    [Fact]
    public void StandardNormal_ExtremeTails_AreOpposite()
    {
        Assert.Equal(-Distributions.StandardNormal(0UL), Distributions.StandardNormal(ulong.MaxValue));
    }

    [Fact]
    public void StandardNormal_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(NormalVectors(), DistributionGoldenVectors.Normal);
    }

    [Theory]
    [InlineData("0", "0.5")]
    [InlineData("1", "0.8413447460685429485852325456")]
    [InlineData("-1", "0.1586552539314570514147674544")]
    [InlineData("1.959963984540054", "0.9750000000000000")]
    public void NormalReferenceCdf_MatchesPublishedDigits(string x, string expected)
    {
        decimal actual = NormalReference.Cdf(double.Parse(x, CultureInfo.InvariantCulture));

        Assert.InRange(Math.Abs(actual - decimal.Parse(expected, CultureInfo.InvariantCulture)), 0m, 1e-15m);
    }

    [Fact]
    public void Weibull_SampleAndTails_IsWithinAbsoluteToleranceOfReference()
    {
        foreach (var (bits, scale, shape) in WeibullArguments())
        {
            decimal u = DecimalReference.FromDouble(Distributions.OpenUnit(bits));
            decimal exponent = LogOf(-DecimalReference.Log(Distributions.OpenUnit(bits))) / DecimalReference.FromDouble(shape);
            decimal expected = DecimalReference.FromDouble(scale) * NormalReference.Exp(exponent);
            decimal actual = DecimalReference.FromDouble(Distributions.Weibull(bits, scale, shape));

            Assert.True(
                Math.Abs(actual - expected) <= (decimal)Tolerance,
                $"u {u}, scale {scale:R}, shape {shape:R}: expected {expected}, got {actual}");
        }
    }

    [Fact]
    public void Weibull_IsScaleTimesExpOfLogOfMinusLogOverShape()
    {
        foreach (var (bits, scale, shape) in WeibullArguments())
        {
            double expected = scale * DetMath.Exp(DetMath.Log(-DetMath.Log(Distributions.OpenUnit(bits))) / shape);

            Assert.Equal(DetMathVectors.Hex(expected), DetMathVectors.Hex(Distributions.Weibull(bits, scale, shape)));
        }
    }

    [Fact]
    public void Weibull_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(WeibullVectors(), DistributionGoldenVectors.Weibull);
    }

    // A shape below 1 would need exponents far outside the domain of Exp for some bits: it is rejected for all of them.
    [Theory]
    [InlineData(0.0, 2.0)]
    [InlineData(-1.0, 2.0)]
    [InlineData(double.NaN, 2.0)]
    [InlineData(double.PositiveInfinity, 2.0)]
    [InlineData(4.5, 0.0)]
    [InlineData(4.5, -2.0)]
    [InlineData(4.5, 0.9999999999999999)]
    [InlineData(4.5, double.NaN)]
    [InlineData(4.5, double.PositiveInfinity)]
    public void Weibull_ScaleOrShapeOutsideDomain_Throws(double scale, double shape)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Distributions.Weibull(0x8000000000000000UL, scale, shape));
    }

    // Bits 0 give the largest draw, 53 ln 2 times the scale.
    [Fact]
    public void Weibull_ResultThatOverflows_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Distributions.Weibull(0UL, double.MaxValue, 1.0));
    }

    [Fact]
    public void RingPoint_UsesTheAngleAndAreaUniformRadiusOfTheFormula()
    {
        foreach (var (angleBits, radiusBits, min, max) in RingArguments())
        {
            RingOffset point = Distributions.RingPoint(angleBits, radiusBits, min, max);

            double angle = TwoPi * Distributions.Unit(angleBits);
            double radius = Math.Min(
                DetMath.Sqrt((min * min) + (Distributions.Unit(radiusBits) * ((max * max) - (min * min)))), max);
            AssertSameBits(angle, point.Angle);
            AssertSameBits(radius, point.Radius);
            AssertSameBits(radius * DetMath.Cos(angle), point.X);
            AssertSameBits(radius * DetMath.Sin(angle), point.Y);
        }
    }

    [Fact]
    public void RingPoint_RadiusStaysBetweenTheTwoRadii()
    {
        foreach (var (angleBits, radiusBits, min, max) in RingArguments())
        {
            Assert.InRange(Distributions.RingPoint(angleBits, radiusBits, min, max).Radius, min, max);
        }
    }

    // The example of colonos/ocio F3: u1 = 0.25, u2 = 0.5, ring 30-250 m.
    [Fact]
    public void RingPoint_ExampleOfTheSpecification()
    {
        RingOffset point = Distributions.RingPoint(0x4000000000000000UL, 0x8000000000000000UL, 30.0, 250.0);

        Assert.Equal(Math.Sqrt(31700.0), point.Radius, Tolerance);
        Assert.Equal(0.0, point.X, Tolerance);
        Assert.Equal(178.04493814764857, point.Y, Tolerance);
    }

    [Theory]
    [InlineData(-1.0, 10.0)]
    [InlineData(10.0, 10.0)]
    [InlineData(10.0, 5.0)]
    [InlineData(double.NaN, 10.0)]
    [InlineData(0.0, double.NaN)]
    [InlineData(0.0, double.PositiveInfinity)]
    [InlineData(0.0, 1e200)]
    public void RingPoint_RadiiOutsideDomain_Throws(double min, double max)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Distributions.RingPoint(0UL, 0UL, min, max));
    }

    [Fact]
    public void RingPoint_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(RingVectors(), DistributionGoldenVectors.Ring);
    }

    [Fact]
    public void Distributions_FromSeveralThreads_GiveTheSameBitsAsFromOne()
    {
        ulong[] bits = SampleBits().ToArray();

        DetMathVectors.AssertSameBitsFromSeveralThreads(Distributions.StandardNormal, bits);
        DetMathVectors.AssertSameBitsFromSeveralThreads(b => Distributions.Weibull(b, 4.5, 2.0), bits);
        DetMathVectors.AssertSameBitsFromSeveralThreads(b => Distributions.RingPoint(b, ~b, 30.0, 250.0).X, bits);
    }

    private static IEnumerable<string> NormalVectors() =>
        VectorBits().Select(b => $"{b:X16}:{DetMathVectors.Hex(Distributions.StandardNormal(b))}");

    private static IEnumerable<string> WeibullVectors() => VectorBits().Select((b, i) =>
    {
        var (scale, shape) = WeibullParameters[i % WeibullParameters.Length];

        return string.Join(':', $"{b:X16}", DetMathVectors.Hex(scale), DetMathVectors.Hex(shape),
            DetMathVectors.Hex(Distributions.Weibull(b, scale, shape)));
    });

    private static IEnumerable<string> RingVectors() => VectorBits().Select((b, i) =>
    {
        var (min, max) = Rings[i % Rings.Length];
        RingOffset point = Distributions.RingPoint(b, ~b * BitSpread, min, max);

        return string.Join(':', $"{b:X16}", DetMathVectors.Hex(min), DetMathVectors.Hex(max),
            DetMathVectors.Hex(point.Radius), DetMathVectors.Hex(point.X), DetMathVectors.Hex(point.Y));
    });

    private static IEnumerable<ulong> SampleBits() =>
        new[] { 0UL, ulong.MaxValue }.Concat(Enumerable.Range(1, SampleSize).Select(i => unchecked((ulong)i * BitSpread)));

    // Edges, both sides of the changes of piece of AS 241 (u = 0.075, 0.925, e^-25) and a spread sample.
    private static IEnumerable<ulong> VectorBits() =>
        SampleBits().Concat(Neighbourhood([0.075, 0.5, 0.925, 1.3887943864964021e-11, 1.0 - 1.3887943864964021e-11], 1, 2));

    // The vectors, both tails down to 2^-53, wider neighbourhoods of the changes of piece and an even grid.
    private static IEnumerable<ulong> NormalBits()
    {
        var tails = Enumerable.Range(1, 52)
            .Select(e => BitsNear(Math.ScaleB(1.0, -e)))
            .SelectMany(b => new[] { b, ~b });
        var neighbourhoods = Neighbourhood(
            [0.075, 0.5, 0.925, 1.3887943864964021e-11, 1.0 - 1.3887943864964021e-11], 1UL << 12, 20);
        var grid = Enumerable.Range(1, 999).Select(i => BitsNear(i / 1000.0));

        return VectorBits().Concat(tails).Concat(neighbourhoods).Concat(grid);
    }

    // steps draws on each side of every probability, separated by stride values of OpenUnit.
    private static IEnumerable<ulong> Neighbourhood(double[] probabilities, ulong stride, int steps) =>
        probabilities.SelectMany(p => Enumerable.Range(-steps, (2 * steps) + 1)
            .Select(i => unchecked(BitsNear(p) + (ulong)((long)i * (long)(stride << 12)))));

    // The bits whose OpenUnit is closest to a probability.
    private static ulong BitsNear(double probability) =>
        (ulong)Math.Min(Math.Floor(probability * TwoTo52), TwoTo52 - 1.0) << 12;

    private static IEnumerable<(ulong Bits, double Scale, double Shape)> WeibullArguments() =>
        VectorBits().SelectMany(b => WeibullParameters.Select(p => (b, p.Scale, p.Shape)));

    private static IEnumerable<(ulong AngleBits, ulong RadiusBits, double Min, double Max)> RingArguments() =>
        VectorBits().SelectMany(b => Rings.SelectMany(
            r => new[] { (b, ~b * BitSpread, r.Min, r.Max), (~b, b, r.Min, r.Max) }));

    // ln of a positive decimal: the rounding to double is corrected to first order.
    private static decimal LogOf(decimal x)
    {
        double rounded = (double)x;

        return DecimalReference.Log(rounded) + ((x - DecimalReference.FromDouble(rounded)) / x);
    }

    private static void AssertSameBits(double expected, double actual) =>
        Assert.Equal(DetMathVectors.Hex(expected), DetMathVectors.Hex(actual));
}

/// <summary>
/// Golden vectors of ADR-0004 D7: the 64 input bits, then parameters and results as bits of double. Frozen after the
/// error tests passed. A changed bit needs a new <c>DetMath.Version</c> and the user's approval.
/// </summary>
file static class DistributionGoldenVectors
{
    public const string Normal = "";

    public const string Weibull = "";

    public const string Ring = "";
}
