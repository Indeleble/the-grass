using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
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
    [InlineData(1.0, "0.8414709848078965066525023216", "0.5403023058681397174009366074")]
    [InlineData(3.141592653589793, "0.0000000000000001224646799147", "-1")]
    [InlineData(1.5707963267948966, "1", "0.0000000000000000612323399574")]
    public void DecimalReferenceSinAndCos_MatchPublishedDigits(double x, string sin, string cos)
    {
        Assert.InRange(Math.Abs(DecimalReference.Sin(x) - Parse(sin)), 0m, 1e-26m);
        Assert.InRange(Math.Abs(DecimalReference.Cos(x) - Parse(cos)), 0m, 1e-26m);
    }

    [Fact]
    public void DecimalReferenceSinAndCos_AgreeWithSystemMathToAFewUlps()
    {
        AssertAbsoluteError(Math.Sin, DecimalReference.Sin, Grid(), 1e-15m);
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

    private static decimal Parse(string digits) => decimal.Parse(digits, CultureInfo.InvariantCulture);
}

/// <summary>Helpers shared by the golden vector and determinism tests of story 008.</summary>
internal static class DetMathVectors
{
    private const double GoldenRatioFraction = 0.6180339887498949;
    private const int Threads = 8;

    /// <summary>A fixed, well spread position in [0, 1): a sample without any source of randomness.</summary>
    public static double Spread(int i)
    {
        double position = i * GoldenRatioFraction;

        return position - Math.Floor(position);
    }

    public static double Neighbour(double x, int ulps)
    {
        for (; ulps > 0; ulps--)
        {
            x = Math.BitIncrement(x);
        }

        for (; ulps < 0; ulps++)
        {
            x = Math.BitDecrement(x);
        }

        return x;
    }

    public static string Hex(double x) => BitConverter.DoubleToInt64Bits(x).ToString("X16", CultureInfo.InvariantCulture);

    // The tables list the arguments too, so a change in the generators cannot silently change what is frozen.
    public static void AssertFrozen(IEnumerable<string> current, string table)
    {
        var frozen = table.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(frozen, current);
    }

    public static void AssertSameBitsFromSeveralThreads<T>(Func<T, double> function, T[] arguments)
    {
        long[] Evaluate() => arguments.Select(x => BitConverter.DoubleToInt64Bits(function(x))).ToArray();

        long[] alone = Evaluate();
        var shared = new long[Threads][];
        var threads = Enumerable.Range(0, Threads)
            .Select(t => new Thread(() => shared[t] = Evaluate()))
            .ToList();

        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());

        Assert.All(shared, bits => Assert.Equal(alone, bits));
    }
}
