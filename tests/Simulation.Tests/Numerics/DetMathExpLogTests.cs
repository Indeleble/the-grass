using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathExpLogTests
{
    // Declared domain: what SP-4 measured in its loads W2-W5 (story 007, ADR-0004 D6).
    private const double ExpMin = -20.0;
    private const double ExpMax = 2.0;
    private const double LogMin = 1.0 / 4294967296.0; // 2^-32
    private const double LogMax = 22.18070977791825; // 32 ln 2 = -ln(2^-32)

    private const double Ln2 = 0.69314718055994530942;
    private const double Sqrt2 = 1.41421356237309504880;
    private const double GoldenRatioFraction = 0.6180339887498949;

    // Technical tolerance of the test (CA-N007-2); SP-4 measured ~1e-15.
    private const decimal RelativeTolerance = 1e-12m;

    private const int SampleSize = 24;
    private const int Threads = 8;

    [Fact]
    public void Exp_SampleAndGrid_IsWithinRelativeToleranceOfReference()
    {
        AssertRelativeError(DetMath.Exp, DecimalReference.Exp, ExpArguments().Concat(ExpGrid()), RelativeTolerance);
    }

    [Fact]
    public void Log_SampleAndGrid_IsWithinRelativeToleranceOfReference()
    {
        AssertRelativeError(DetMath.Log, DecimalReference.Log, LogArguments().Concat(LogGrid()), RelativeTolerance);
    }

    [Theory]
    [InlineData(-20.000000000000004)]
    [InlineData(2.0000000000000004)]
    [InlineData(-1e300)]
    [InlineData(1e300)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void Exp_ArgumentOutsideDomain_Throws(double x)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Exp(x));
    }

    [Theory]
    [InlineData(2.328306436538696e-10)]
    [InlineData(22.180709777918253)]
    [InlineData(double.Epsilon)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(1e300)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void Log_ArgumentOutsideDomain_Throws(double x)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Log(x));
    }

    // Apart from the theory: xUnit counts -0.0 as a duplicate of 0.0.
    [Fact]
    public void Log_NegativeZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DetMath.Log(-0.0));
    }

    [Fact]
    public void Version_IsOne()
    {
        Assert.Equal(1, DetMath.Version);
    }

    [Fact]
    public void Exp_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        AssertSameBitsFromSeveralThreads(DetMath.Exp, ExpArguments().Concat(ExpGrid()).ToArray());
    }

    [Fact]
    public void Log_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        AssertSameBitsFromSeveralThreads(DetMath.Log, LogArguments().Concat(LogGrid()).ToArray());
    }

    // The reference is verified on its own, against published digits and an independent library.
    [Theory]
    [InlineData(1.0, "2.718281828459045235360287471")]
    [InlineData(-1.0, "0.3678794411714423215955237702")]
    [InlineData(2.0, "7.389056098930650227230427461")]
    [InlineData(-20.0, "0.0000000020611536224385578280")]
    public void DecimalReferenceExp_MatchesPublishedDigits(double x, string expected)
    {
        AssertClose(Parse(expected), DecimalReference.Exp(x), 1e-18m);
    }

    [Theory]
    [InlineData(2.0, "0.6931471805599453094172321215")]
    [InlineData(10.0, "2.302585092994045684017991455")]
    [InlineData(0.5, "-0.6931471805599453094172321215")]
    public void DecimalReferenceLog_MatchesPublishedDigits(double x, string expected)
    {
        AssertClose(Parse(expected), DecimalReference.Log(x), 1e-24m);
    }

    [Fact]
    public void DecimalReference_ExpOfLog_ReturnsTheArgument()
    {
        foreach (double x in LogGrid())
        {
            // Exp takes a double, so the rounding of the logarithm to double is corrected to first order.
            decimal log = DecimalReference.Log(x);
            double rounded = (double)log;
            decimal back = DecimalReference.Exp(rounded) * (1m + (log - DecimalReference.FromDouble(rounded)));

            AssertClose(DecimalReference.FromDouble(x), back, 1e-16m);
        }
    }

    // System.Math is not deterministic across machines, but it is an independent witness to about one ulp.
    [Fact]
    public void DecimalReference_AgreesWithSystemMathToAFewUlps()
    {
        AssertRelativeError(Math.Exp, DecimalReference.Exp, ExpGrid(), 1e-15m);
        AssertRelativeError(Math.Log, DecimalReference.Log, LogGrid(), 1e-15m);
    }

    [Fact]
    public void DecimalReferenceFromDouble_KeepsTheExactBinaryValue()
    {
        Assert.Equal(0.1000000000000000055511151231m, DecimalReference.FromDouble(0.1));
        Assert.Equal(-1.0000000000000002220446049250m, DecimalReference.FromDouble(-1.0000000000000002));
    }

    // Edges, both sides of every change of n = round(x / ln 2), and a fixed spread sample.
    private static IEnumerable<double> ExpArguments()
    {
        double[] edges =
        [
            ExpMin, Math.BitIncrement(ExpMin), -1.0, -double.Epsilon, -0.0, 0.0, double.Epsilon, 1.0,
            Math.BitDecrement(ExpMax), ExpMax,
        ];
        var reductionChanges = Enumerable.Range(-29, 32)
            .Select(k => (k + 0.5) * Ln2)
            .SelectMany(x => new[] { Neighbour(x, -4), Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => ExpMin + ((ExpMax - ExpMin) * Spread(i)));

        return edges.Concat(reductionChanges).Concat(sample);
    }

    // Edges, the neighbourhood of 1, both sides of the mantissa split (sqrt 2) and of exponent changes, and a sample.
    private static IEnumerable<double> LogArguments()
    {
        double[] edges =
        [
            LogMin, Math.BitIncrement(LogMin), Math.BitDecrement(1.0), 1.0, Math.BitIncrement(1.0),
            Math.BitDecrement(LogMax), LogMax,
        ];
        var mantissaSplits = new[] { -32, -31, -16, -2, -1, 0, 1, 2, 3 }
            .Select(e => Math.ScaleB(Sqrt2, e))
            .SelectMany(x => new[] { x, Math.BitIncrement(x) });
        var exponentChanges = new[] { -31, -16, -2, -1, 1, 2, 3, 4 }
            .Select(e => Math.ScaleB(1.0, e))
            .SelectMany(x => new[] { Math.BitDecrement(x), x });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => Math.ScaleB(1.0 + Spread(i), (i * 7 % 36) - 32));

        return edges.Concat(mantissaSplits).Concat(exponentChanges).Concat(sample);
    }

    private static IEnumerable<double> ExpGrid() =>
        Enumerable.Range(0, 4001).Select(i => ExpMin + ((ExpMax - ExpMin) * i / 4000.0));

    private static IEnumerable<double> LogGrid() =>
        Enumerable.Range(-32, 37)
            .SelectMany(e => Enumerable.Range(0, 128).Select(j => Math.ScaleB(1.0 + (j / 128.0), e)))
            .Where(x => x <= LogMax);

    private static double Spread(int i)
    {
        double position = i * GoldenRatioFraction;

        return position - Math.Floor(position);
    }

    private static double Neighbour(double x, int ulps)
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

    private static void AssertRelativeError(
        Func<double, double> function, Func<double, decimal> reference, IEnumerable<double> arguments, decimal tolerance)
    {
        foreach (double x in arguments)
        {
            AssertClose(reference(x), DecimalReference.FromDouble(function(x)), tolerance, x);
        }
    }

    private static void AssertClose(decimal expected, decimal actual, decimal tolerance, double? argument = null)
    {
        bool close = expected == 0m ? actual == 0m : Math.Abs((actual - expected) / expected) <= tolerance;

        Assert.True(close, $"argument {argument:R}: expected {expected}, got {actual} (tolerance {tolerance})");
    }

    private static void AssertSameBitsFromSeveralThreads(Func<double, double> function, double[] arguments)
    {
        long[] alone = Bits(function, arguments);
        var shared = new long[Threads][];
        var threads = Enumerable.Range(0, Threads)
            .Select(t => new Thread(() => shared[t] = Bits(function, arguments)))
            .ToList();

        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());

        Assert.All(shared, bits => Assert.Equal(alone, bits));
    }

    private static long[] Bits(Func<double, double> function, double[] arguments) =>
        arguments.Select(x => BitConverter.DoubleToInt64Bits(function(x))).ToArray();

    private static decimal Parse(string digits) =>
        decimal.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
}
