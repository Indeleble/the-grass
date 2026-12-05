using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathTrigTests
{
    // Declared domain of the angles: what SP-4 measured (story 008, ADR-0004 D6).
    private const double TwoPi = 6.283185307179586;
    private const double HalfPi = TwoPi / 4.0;

    // Technical tolerance of the test (CA-N008-1); SP-4 measured ~1e-15.
    private const decimal AbsoluteTolerance = 1e-12m;

    private const int SampleSize = 24;
    private const int GridSteps = 4000;

    [Fact]
    public void Sin_SampleAndGrid_IsWithinAbsoluteToleranceOfReference()
    {
        AssertAbsoluteError(DetMath.Sin, DecimalReference.Sin, AllArguments(), AbsoluteTolerance);
    }

    [Fact]
    public void Cos_SampleAndGrid_IsWithinAbsoluteToleranceOfReference()
    {
        AssertAbsoluteError(DetMath.Cos, DecimalReference.Cos, AllArguments(), AbsoluteTolerance);
    }

    [Fact]
    public void Sin_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Sin, GoldenArguments()), DetMathGoldenVectors.Sin);
    }

    [Fact]
    public void Cos_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Cos, GoldenArguments()), DetMathGoldenVectors.Cos);
    }

    [Theory]
    [InlineData(-double.Epsilon)]
    [InlineData(6.283185307179587)]
    [InlineData(-1.0)]
    [InlineData(7.0)]
    [InlineData(1e300)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void Sin_AngleOutsideDomain_Throws(double radians)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Sin(radians));
    }

    [Theory]
    [InlineData(-double.Epsilon)]
    [InlineData(6.283185307179587)]
    [InlineData(-1.0)]
    [InlineData(7.0)]
    [InlineData(1e300)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void Cos_AngleOutsideDomain_Throws(double radians)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Cos(radians));
    }

    [Fact]
    public void Sin_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        DetMathVectors.AssertSameBitsFromSeveralThreads(DetMath.Sin, AllArguments().ToArray());
    }

    [Fact]
    public void Cos_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        DetMathVectors.AssertSameBitsFromSeveralThreads(DetMath.Cos, AllArguments().ToArray());
    }

    // The reference is verified on its own, against published digits and an independent library.
    // The last two rows are the distance from the double nearest to pi, and to pi / 2, to the real number.
    [Theory]
    [InlineData(1.0, "0.8414709848078965066525023216")]
    [InlineData(3.141592653589793, "0.0000000000000001224646799147")]
    [InlineData(1.5707963267948966, "1")]
    public void DecimalReferenceSin_MatchesPublishedDigits(double x, string expected)
    {
        AssertMatchesPublishedDigits(expected, DecimalReference.Sin(x));
    }

    [Theory]
    [InlineData(1.0, "0.5403023058681397174009366074")]
    [InlineData(3.141592653589793, "-1")]
    [InlineData(1.5707963267948966, "0.0000000000000000612323399574")]
    public void DecimalReferenceCos_MatchesPublishedDigits(double x, string expected)
    {
        AssertMatchesPublishedDigits(expected, DecimalReference.Cos(x));
    }

    [Fact]
    public void DecimalReferenceSin_AgreesWithSystemMathToAFewUlps()
    {
        AssertAbsoluteError(Math.Sin, DecimalReference.Sin, Grid(), 1e-15m);
    }

    [Fact]
    public void DecimalReferenceCos_AgreesWithSystemMathToAFewUlps()
    {
        AssertAbsoluteError(Math.Cos, DecimalReference.Cos, Grid(), 1e-15m);
    }

    // Edges, the multiples of pi / 2 where a quadrant ends, both sides of every change of the reduction
    // k = round(x / (pi / 2)), and a fixed spread sample.
    private static IEnumerable<double> GoldenArguments()
    {
        double[] edges = [-0.0, 0.0, double.Epsilon, 1e-8, 1.0, Math.BitDecrement(TwoPi), TwoPi];
        var quadrantEnds = Enumerable.Range(1, 3)
            .Select(k => k * HalfPi)
            .SelectMany(x => new[] { Math.BitDecrement(x), x, Math.BitIncrement(x) });
        var reductionChanges = Enumerable.Range(0, 4)
            .Select(k => (k + 0.5) * HalfPi)
            .SelectMany(x => new[] { DetMathVectors.Neighbour(x, -4), DetMathVectors.Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize).Select(i => TwoPi * DetMathVectors.Spread(i));

        return edges.Concat(quadrantEnds).Concat(reductionChanges).Concat(sample);
    }

    private static IEnumerable<double> Grid() =>
        Enumerable.Range(0, GridSteps + 1).Select(i => Math.Min(TwoPi * i / GridSteps, TwoPi));

    private static IEnumerable<double> AllArguments() => GoldenArguments().Concat(Grid());

    private static void AssertMatchesPublishedDigits(string expected, decimal actual) =>
        Assert.InRange(Math.Abs(actual - DecimalReference.Parse(expected)), 0m, 1e-26m);

    private static void AssertAbsoluteError(
        Func<double, double> function, Func<double, decimal> reference, IEnumerable<double> arguments, decimal tolerance)
    {
        foreach (double x in arguments)
        {
            decimal expected = reference(x);
            decimal actual = DecimalReference.FromDouble(function(x));

            Assert.True(
                Math.Abs(actual - expected) <= tolerance,
                $"argument {x:R}: expected {expected}, got {actual} (tolerance {tolerance})");
        }
    }
}
