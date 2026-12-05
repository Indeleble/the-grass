using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathExpLogTests
{
    // First domain: what SP-4 measured in its loads W2-W5 (story 007, ADR-0004 D6). Its golden vectors stay frozen.
    private const double FirstExpMin = -20.0;
    private const double FirstExpMax = 2.0;
    private const double FirstLogMin = DetMathVectors.FirstLogMin;
    private const double FirstLogMax = DetMathVectors.FirstLogMax;

    // Declared domain since story 009: what the distributions need from every OpenUnit and a Weibull shape >= 1.
    private const double WideExpMin = -37.0;
    private const double WideExpMax = 4.0;
    private const double WideLogMin = 1.0 / 9007199254740992.0; // 2^-53, the smallest OpenUnit
    private const double WideLogMax = 36.7368005696771; // 53 ln 2 = -ln(2^-53)

    private const double Ln2 = 0.69314718055994530942;
    private const double Sqrt2 = 1.41421356237309504880;

    // Technical tolerance of the test (CA-N007-2); SP-4 measured ~1e-15.
    private const decimal RelativeTolerance = 1e-12m;

    private const int SampleSize = 24;

    [Fact]
    public void Exp_SampleAndGrid_IsWithinRelativeToleranceOfReference()
    {
        AssertRelativeError(DetMath.Exp, DecimalReference.Exp, ExpArguments().Concat(ExpGrid()), RelativeTolerance);
    }

    [Fact]
    public void Log_SampleAndGrid_IsWithinRelativeToleranceOfReference()
    {
        var arguments = LogArguments().Concat(LogGrid()).Where(x => !IsNeighbourOfOne(x));

        AssertRelativeError(DetMath.Log, DecimalReference.Log, arguments, RelativeTolerance);
    }

    // Next to 1 the logarithm is about 1e-16, where the 28 places of decimal leave the reference only twelve
    // digits. There ln(1 + d) = d - d^2 / 2 is exact to double precision, so it is the reference.
    [Theory]
    [InlineData(0.9999999999999999)]
    [InlineData(1.0000000000000002)]
    public void Log_NeighbourOfOne_IsWithinRelativeToleranceOfSeries(double x)
    {
        double d = x - 1.0;
        double expected = d - (d * d / 2.0);

        Assert.InRange(Math.Abs((DetMath.Log(x) - expected) / expected), 0.0, (double)RelativeTolerance);
    }

    [Fact]
    public void Exp_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Exp, ExpArguments()), DetMathGoldenVectors.Exp);
    }

    [Fact]
    public void Log_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Log, LogArguments()), DetMathGoldenVectors.Log);
    }

    [Theory]
    [InlineData(-37.00000000000001)]
    [InlineData(4.000000000000001)]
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
    [InlineData(1.1102230246251564e-16)]
    [InlineData(36.73680056967711)]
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

    // Below -20 the 28 places of decimal leave e^x too few digits, so the reciprocal is compared with e^-x.
    [Fact]
    public void Exp_BelowTheFirstDomain_IsWithinRelativeToleranceOfReference()
    {
        foreach (double x in ExpAddedBelow().Concat(Grid(WideExpMin, FirstExpMin)))
        {
            AssertClose(DecimalReference.Exp(-x), DecimalReference.FromDouble(1.0 / DetMath.Exp(x)), RelativeTolerance, x);
        }
    }

    [Fact]
    public void Exp_AboveTheFirstDomain_IsWithinRelativeToleranceOfReference()
    {
        var arguments = ExpAddedAbove().Concat(Grid(FirstExpMax, WideExpMax));

        AssertRelativeError(DetMath.Exp, DecimalReference.Exp, arguments, RelativeTolerance);
    }

    [Fact]
    public void Log_OnTheAddedStretches_IsWithinRelativeToleranceOfReference()
    {
        var arguments = LogAdded().Concat(Grid(WideLogMin, FirstLogMin)).Concat(Grid(FirstLogMax, WideLogMax));

        AssertRelativeError(DetMath.Log, DecimalReference.Log, arguments, RelativeTolerance);
    }

    [Fact]
    public void Exp_GoldenVectorsOfTheAddedStretches_AreBitIdentical()
    {
        var arguments = ExpAddedBelow().Concat(ExpAddedAbove());

        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Exp, arguments), DetMathGoldenVectors.ExpAdded);
    }

    [Fact]
    public void Log_GoldenVectorsOfTheAddedStretches_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(DetMathVectors.Of(DetMath.Log, LogAdded()), DetMathGoldenVectors.LogAdded);
    }

    [Fact]
    public void Version_IsOne()
    {
        Assert.Equal(1, DetMath.Version);
    }

    [Fact]
    public void Exp_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        DetMathVectors.AssertSameBitsFromSeveralThreads(DetMath.Exp, ExpArguments().Concat(ExpGrid()).ToArray());
    }

    [Fact]
    public void Log_FromSeveralThreads_GivesTheSameBitsAsFromOne()
    {
        DetMathVectors.AssertSameBitsFromSeveralThreads(DetMath.Log, LogArguments().Concat(LogGrid()).ToArray());
    }

    // The reference is verified on its own, against published digits and an independent library.
    [Theory]
    [InlineData(1.0, "2.718281828459045235360287471")]
    [InlineData(-1.0, "0.3678794411714423215955237702")]
    [InlineData(2.0, "7.389056098930650227230427461")]
    [InlineData(-20.0, "0.0000000020611536224385578280")]
    public void DecimalReferenceExp_MatchesPublishedDigits(double x, string expected)
    {
        AssertClose(DecimalReference.Parse(expected), DecimalReference.Exp(x), 1e-18m);
    }

    [Theory]
    [InlineData(2.0, "0.6931471805599453094172321215")]
    [InlineData(10.0, "2.302585092994045684017991455")]
    [InlineData(0.5, "-0.6931471805599453094172321215")]
    public void DecimalReferenceLog_MatchesPublishedDigits(double x, string expected)
    {
        AssertClose(DecimalReference.Parse(expected), DecimalReference.Log(x), 1e-24m);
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
            FirstExpMin, Math.BitIncrement(FirstExpMin), -1.0, -double.Epsilon, -0.0, 0.0, double.Epsilon, 1.0,
            Math.BitDecrement(FirstExpMax), FirstExpMax,
        ];
        var reductionChanges = Enumerable.Range(-29, 32)
            .Select(k => (k + 0.5) * Ln2)
            .SelectMany(x => new[] { DetMathVectors.Neighbour(x, -4), DetMathVectors.Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => FirstExpMin + ((FirstExpMax - FirstExpMin) * DetMathVectors.Spread(i)));

        return edges.Concat(reductionChanges).Concat(sample);
    }

    // Edges, the neighbourhood of 1, both sides of the mantissa split (sqrt 2) and of exponent changes, and a sample.
    private static IEnumerable<double> LogArguments()
    {
        double[] edges =
        [
            FirstLogMin, Math.BitIncrement(FirstLogMin), Math.BitDecrement(1.0), 1.0, Math.BitIncrement(1.0),
            Math.BitDecrement(FirstLogMax), FirstLogMax,
        ];
        var mantissaSplits = Enumerable.Range(-32, 36)
            .Select(e => Math.ScaleB(Sqrt2, e))
            .SelectMany(x => new[] { x, Math.BitIncrement(x) });
        var exponentChanges = Enumerable.Range(-31, 36)
            .Select(e => Math.ScaleB(1.0, e))
            .SelectMany(x => new[] { Math.BitDecrement(x), x });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => Math.ScaleB(1.0 + DetMathVectors.Spread(i), (i * 7 % 36) - 32));

        return edges.Concat(mantissaSplits).Concat(exponentChanges).Concat(sample);
    }

    private static IEnumerable<double> ExpGrid() =>
        Enumerable.Range(0, 4001).Select(i => FirstExpMin + ((FirstExpMax - FirstExpMin) * i / 4000.0));

    private static IEnumerable<double> LogGrid() =>
        Enumerable.Range(-32, 37)
            .SelectMany(e => Enumerable.Range(0, 128).Select(j => Math.ScaleB(1.0 + (j / 128.0), e)))
            .Where(x => x <= FirstLogMax);

    // The added stretches: their edges, both sides of every change of n or of binary exponent, and a spread sample.
    private static IEnumerable<double> ExpAddedBelow()
    {
        double[] edges = [WideExpMin, Math.BitIncrement(WideExpMin), -36.7368005696771, Math.BitDecrement(FirstExpMin)];
        var reductionChanges = Enumerable.Range(-53, 24)
            .Select(k => (k + 0.5) * Ln2)
            .SelectMany(x => new[] { DetMathVectors.Neighbour(x, -4), DetMathVectors.Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => WideExpMin + ((FirstExpMin - WideExpMin) * DetMathVectors.Spread(i)));

        return edges.Concat(reductionChanges).Concat(sample);
    }

    private static IEnumerable<double> ExpAddedAbove()
    {
        double[] edges = [Math.BitIncrement(FirstExpMax), Math.BitDecrement(WideExpMax), WideExpMax];
        var reductionChanges = Enumerable.Range(3, 3)
            .Select(k => (k + 0.5) * Ln2)
            .SelectMany(x => new[] { DetMathVectors.Neighbour(x, -4), DetMathVectors.Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => FirstExpMax + ((WideExpMax - FirstExpMax) * DetMathVectors.Spread(i)));

        return edges.Concat(reductionChanges).Concat(sample);
    }

    private static IEnumerable<double> LogAdded()
    {
        double[] edges =
        [
            WideLogMin, Math.BitIncrement(WideLogMin), Math.BitDecrement(FirstLogMin), Math.BitIncrement(FirstLogMax),
            32.0, Math.BitDecrement(32.0), Math.BitDecrement(WideLogMax), WideLogMax,
        ];
        var mantissaSplits = Enumerable.Range(-53, 21)
            .Select(e => Math.ScaleB(Sqrt2, e))
            .SelectMany(x => new[] { x, Math.BitIncrement(x) });
        var exponentChanges = Enumerable.Range(-52, 20)
            .Select(e => Math.ScaleB(1.0, e))
            .SelectMany(x => new[] { Math.BitDecrement(x), x });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => Math.ScaleB(1.0 + DetMathVectors.Spread(i), (i * 7 % 20) - 52));

        return edges.Concat(mantissaSplits).Concat(exponentChanges).Concat(sample);
    }

    private static IEnumerable<double> Grid(double from, double to) =>
        Enumerable.Range(0, 1001).Select(i => i == 1000 ? to : from + ((to - from) * i / 1000.0));

    private static bool IsNeighbourOfOne(double x) => x == Math.BitDecrement(1.0) || x == Math.BitIncrement(1.0);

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
}
