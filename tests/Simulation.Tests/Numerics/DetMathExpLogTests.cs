using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathExpLogTests
{
    // First domain: what SP-4 measured in its loads W2-W5 (story 007, ADR-0004 D6). Its golden vectors stay frozen.
    private const double ExpMin = -20.0;
    private const double ExpMax = 2.0;
    private const double LogMin = 1.0 / 4294967296.0; // 2^-32
    private const double LogMax = 22.18070977791825; // 32 ln 2 = -ln(2^-32)

    // Declared domain since story 009: what the distributions need from every OpenUnit and a Weibull shape >= 1.
    private const double WideExpMin = -37.0;
    private const double WideExpMax = 4.0;
    private const double WideLogMin = 1.0 / 9007199254740992.0; // 2^-53, the smallest OpenUnit
    private const double WideLogMax = 36.7368005696771; // 53 ln 2 = -ln(2^-53)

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
        AssertGoldenVectors(DetMath.Exp, ExpArguments(), DetMathGoldenVectors.Exp);
    }

    [Fact]
    public void Log_GoldenVectors_AreBitIdentical()
    {
        AssertGoldenVectors(DetMath.Log, LogArguments(), DetMathGoldenVectors.Log);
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
        foreach (double x in ExpAddedBelow().Concat(Grid(WideExpMin, ExpMin)))
        {
            AssertClose(DecimalReference.Exp(-x), DecimalReference.FromDouble(1.0 / DetMath.Exp(x)), RelativeTolerance, x);
        }
    }

    [Fact]
    public void Exp_AboveTheFirstDomain_IsWithinRelativeToleranceOfReference()
    {
        var arguments = ExpAddedAbove().Concat(Grid(ExpMax, WideExpMax));

        AssertRelativeError(DetMath.Exp, DecimalReference.Exp, arguments, RelativeTolerance);
    }

    [Fact]
    public void Log_OnTheAddedStretches_IsWithinRelativeToleranceOfReference()
    {
        var arguments = LogAdded().Concat(Grid(WideLogMin, LogMin)).Concat(Grid(LogMax, WideLogMax));

        AssertRelativeError(DetMath.Log, DecimalReference.Log, arguments, RelativeTolerance);
    }

    [Fact]
    public void Exp_GoldenVectorsOfTheAddedStretches_AreBitIdentical()
    {
        AssertGoldenVectors(DetMath.Exp, ExpAddedBelow().Concat(ExpAddedAbove()), DetMathGoldenVectors.ExpAdded);
    }

    [Fact]
    public void Log_GoldenVectorsOfTheAddedStretches_AreBitIdentical()
    {
        AssertGoldenVectors(DetMath.Log, LogAdded(), DetMathGoldenVectors.LogAdded);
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
        var mantissaSplits = Enumerable.Range(-32, 36)
            .Select(e => Math.ScaleB(Sqrt2, e))
            .SelectMany(x => new[] { x, Math.BitIncrement(x) });
        var exponentChanges = Enumerable.Range(-31, 36)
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

    // The added stretches: their edges, both sides of every change of n or of binary exponent, and a spread sample.
    private static IEnumerable<double> ExpAddedBelow()
    {
        double[] edges = [WideExpMin, Math.BitIncrement(WideExpMin), -36.7368005696771, Math.BitDecrement(ExpMin)];
        var reductionChanges = Enumerable.Range(-53, 24)
            .Select(k => (k + 0.5) * Ln2)
            .SelectMany(x => new[] { Neighbour(x, -4), Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize).Select(i => WideExpMin + ((ExpMin - WideExpMin) * Spread(i)));

        return edges.Concat(reductionChanges).Concat(sample);
    }

    private static IEnumerable<double> ExpAddedAbove()
    {
        double[] edges = [Math.BitIncrement(ExpMax), Math.BitDecrement(WideExpMax), WideExpMax];
        var reductionChanges = Enumerable.Range(3, 3)
            .Select(k => (k + 0.5) * Ln2)
            .SelectMany(x => new[] { Neighbour(x, -4), Neighbour(x, 4) });
        var sample = Enumerable.Range(1, SampleSize).Select(i => ExpMax + ((WideExpMax - ExpMax) * Spread(i)));

        return edges.Concat(reductionChanges).Concat(sample);
    }

    private static IEnumerable<double> LogAdded()
    {
        double[] edges =
        [
            WideLogMin, Math.BitIncrement(WideLogMin), Math.BitDecrement(LogMin), Math.BitIncrement(LogMax), 32.0,
            Math.BitDecrement(32.0), Math.BitDecrement(WideLogMax), WideLogMax,
        ];
        var mantissaSplits = Enumerable.Range(-53, 21)
            .Select(e => Math.ScaleB(Sqrt2, e))
            .SelectMany(x => new[] { x, Math.BitIncrement(x) });
        var exponentChanges = Enumerable.Range(-52, 20)
            .Select(e => Math.ScaleB(1.0, e))
            .SelectMany(x => new[] { Math.BitDecrement(x), x });
        var sample = Enumerable.Range(1, SampleSize)
            .Select(i => Math.ScaleB(1.0 + Spread(i), (i * 7 % 20) - 52));

        return edges.Concat(mantissaSplits).Concat(exponentChanges).Concat(sample);
    }

    private static IEnumerable<double> Grid(double from, double to) =>
        Enumerable.Range(0, 1001).Select(i => i == 1000 ? to : from + ((to - from) * i / 1000.0));

    private static bool IsNeighbourOfOne(double x) => x == Math.BitDecrement(1.0) || x == Math.BitIncrement(1.0);

    // The table lists the arguments too, so a change in the generators cannot silently change what is frozen.
    private static void AssertGoldenVectors(Func<double, double> function, IEnumerable<double> arguments, string table)
    {
        var frozen = table.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var current = arguments.Select(x => $"{Hex(x)}:{Hex(function(x))}");

        Assert.Equal(frozen, current);
    }

    private static string Hex(double x) =>
        BitConverter.DoubleToInt64Bits(x).ToString("X16", System.Globalization.CultureInfo.InvariantCulture);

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

/// <summary>
/// Golden vectors of ADR-0004 D7, as "argument:result" bits of double. Frozen after the error tests passed. A result
/// that changes by one bit changes saved games: it needs a new <c>DetMath.Version</c> and the user's approval.
/// </summary>
file static class DetMathGoldenVectors
{
    public const string ExpAdded = "";

    public const string LogAdded = "";

    public const string Exp = """
        C034000000000000:3E21B48655F37267 C033FFFFFFFFFFFF:3E21B48655F37279 BFF0000000000000:3FD78B56362CEF38
        8000000000000001:3FF0000000000000 8000000000000000:3FF0000000000000 0000000000000000:3FF0000000000000
        0000000000000001:3FF0000000000000 3FF0000000000000:4005BF0A8B14576A 3FFFFFFFFFFFFFFF:401D8E64B8D4DDAC
        4000000000000000:401D8E64B8D4DDAE C033C133AB16DB9D:3E26A09E667F3B73 C033C133AB16DB95:3E26A09E667F3C28
        C0330FC1931F09CD:3E36A09E667F3B7F C0330FC1931F09C5:3E36A09E667F3C34 C0325E4F7B2737FE:3E46A09E667F3B74
        C0325E4F7B2737F6:3E46A09E667F3C2A C031ACDD632F662E:3E56A09E667F3B80 C031ACDD632F6626:3E56A09E667F3C35
        C030FB6B4B37945F:3E66A09E667F3B75 C030FB6B4B379457:3E66A09E667F3C2A C03049F9333FC290:3E76A09E667F3B6A
        C03049F9333FC288:3E76A09E667F3C20 C02F310E368FE17C:3E86A09E667F3BA4 C02F310E368FE174:3E86A09E667F3BFE
        C02DCE2A06A03DDD:3E96A09E667F3BA4 C02DCE2A06A03DD5:3E96A09E667F3BFF C02C6B45D6B09A3E:3EA6A09E667F3BA5
        C02C6B45D6B09A36:3EA6A09E667F3C00 C02B0861A6C0F69F:3EB6A09E667F3BA5 C02B0861A6C0F697:3EB6A09E667F3C00
        C029A57D76D15300:3EC6A09E667F3BA6 C029A57D76D152F8:3EC6A09E667F3C00 C028429946E1AF61:3ED6A09E667F3BA6
        C028429946E1AF59:3ED6A09E667F3C01 C026DFB516F20BC2:3EE6A09E667F3BA7 C026DFB516F20BBA:3EE6A09E667F3C02
        C0257CD0E7026824:3EF6A09E667F3B9C C0257CD0E702681C:3EF6A09E667F3BF6 C02419ECB712C485:3F06A09E667F3B9D
        C02419ECB712C47D:3F06A09E667F3BF8 C022B708872320E6:3F16A09E667F3B9E C022B708872320DE:3F16A09E667F3BF8
        C021542457337D47:3F26A09E667F3B9E C021542457337D3F:3F26A09E667F3BF8 C01FE2804E87B34C:3F36A09E667F3BB5
        C01FE2804E87B344:3F36A09E667F3BE2 C01D1CB7EEA86C0E:3F46A09E667F3BB6 C01D1CB7EEA86C06:3F46A09E667F3BE3
        C01A56EF8EC924D0:3F56A09E667F3BB6 C01A56EF8EC924C8:3F56A09E667F3BE4 C01791272EE9DD92:3F66A09E667F3BB7
        C01791272EE9DD8A:3F66A09E667F3BE4 C014CB5ECF0A9654:3F76A09E667F3BB7 C014CB5ECF0A964C:3F76A09E667F3BE4
        C01205966F2B4F16:3F86A09E667F3BB8 C01205966F2B4F0E:3F86A09E667F3BE6 C00E7F9C1E980FAD:3F96A09E667F3BC1
        C00E7F9C1E980FA5:3F96A09E667F3BD8 C008F40B5ED98131:3FA6A09E667F3BC2 C008F40B5ED98129:3FA6A09E667F3BD8
        C003687A9F1AF2B5:3FB6A09E667F3BC2 C003687A9F1AF2AD:3FB6A09E667F3BD8 BFFBB9D3BEB8C86F:3FC6A09E667F3BC7
        BFFBB9D3BEB8C867:3FC6A09E667F3BD2 BFF0A2B23F3BAB77:3FD6A09E667F3BC8 BFF0A2B23F3BAB6F:3FD6A09E667F3BD2
        BFD62E42FEFA39F3:3FE6A09E667F3BCB BFD62E42FEFA39EB:3FE6A09E667F3BCE 3FD62E42FEFA39EB:3FF6A09E667F3BCB
        3FD62E42FEFA39F3:3FF6A09E667F3BCE 3FF0A2B23F3BAB6F:4006A09E667F3BC7 3FF0A2B23F3BAB77:4006A09E667F3BD2
        3FFBB9D3BEB8C867:4016A09E667F3BC7 3FFBB9D3BEB8C86F:4016A09E667F3BD2 C0199CEE283C3E64:3F5B2272AE533CD0
        C02D9CEE283C3E64:3E98E94C12B71D62 BFF35B29E2D2ECB0:3FD316DA540FB84E C02339DC50787CC8:3F118673FBD8EBD3
        C0320429B24B4DFD:3E5016DC130675F8 C011AD94F1697658:3F88A8795448999B C029A5418CD2DA5E:3EC6A34467C1DF24
        3FE8C475F0F06700:400158D984871D88 C01E845F6A1E3184:3F3FD9FC4A28FC19 C030085364969BFA:3E7D3DE56EA9C159
        C0037C77752D5C98:3FB6685C3236F0BD C025AD94F1697658:3EF4925B54A6093F C0333E0602C3CAC5:3E32E2DCD82922A5
        C0169506334B6978:3F6CF1CDEFD9FDE6 C02C18FA2DC3D3EE:3EAA92B05EA26E0F BFDCEE283C3E6400:3FE45CD36E49A002
        C021B5E856001252:3F22B1B7C2CC7F7C C031422FB50F18C2:3E61299ABC72B552 C00D4B59F8F142D8:3F9A4D8AB0453750
        C028214D925A6FE8:3ED825D5D0A967F6 3FF881DACC3B8730:401281128F6BF749 C01B7C77752D5C98:3F50FCF1E0800C4F
        C02E8CB2CEB4CD7E:3E8F313C7078658E BFFAD94F16976580:3FC7E6FFB1C12480
        """;

    public const string Log = """
        3DF0000000000000:C0362E42FEFA39EF 3DF0000000000001:C0362E42FEFA39EF 3FEFFFFFFFFFFFFF:BCA0000000000000
        3FF0000000000000:0000000000000000 3FF0000000000001:3CB0000000000000 40362E42FEFA39EE:4008CB356B3D1AF7
        40362E42FEFA39EF:4008CB356B3D1AF7 3DF6A09E667F3BCD:C035D589F2FE5107 3DF6A09E667F3BCE:C035D589F2FE5108
        3E06A09E667F3BCD:C0352417DB067F38 3E06A09E667F3BCE:C0352417DB067F38 3E16A09E667F3BCD:C03472A5C30EAD68
        3E16A09E667F3BCE:C03472A5C30EAD69 3E26A09E667F3BCD:C033C133AB16DB99 3E26A09E667F3BCE:C033C133AB16DB99
        3E36A09E667F3BCD:C0330FC1931F09C9 3E36A09E667F3BCE:C0330FC1931F09CA 3E46A09E667F3BCD:C0325E4F7B2737FA
        3E46A09E667F3BCE:C0325E4F7B2737FA 3E56A09E667F3BCD:C031ACDD632F662A 3E56A09E667F3BCE:C031ACDD632F662B
        3E66A09E667F3BCD:C030FB6B4B37945B 3E66A09E667F3BCE:C030FB6B4B37945B 3E76A09E667F3BCD:C03049F9333FC28B
        3E76A09E667F3BCE:C03049F9333FC28C 3E86A09E667F3BCD:C02F310E368FE178 3E86A09E667F3BCE:C02F310E368FE178
        3E96A09E667F3BCD:C02DCE2A06A03DD9 3E96A09E667F3BCE:C02DCE2A06A03DD9 3EA6A09E667F3BCD:C02C6B45D6B09A3A
        3EA6A09E667F3BCE:C02C6B45D6B09A3A 3EB6A09E667F3BCD:C02B0861A6C0F69B 3EB6A09E667F3BCE:C02B0861A6C0F69B
        3EC6A09E667F3BCD:C029A57D76D152FC 3EC6A09E667F3BCE:C029A57D76D152FC 3ED6A09E667F3BCD:C028429946E1AF5D
        3ED6A09E667F3BCE:C028429946E1AF5D 3EE6A09E667F3BCD:C026DFB516F20BBE 3EE6A09E667F3BCE:C026DFB516F20BBE
        3EF6A09E667F3BCD:C0257CD0E702681F 3EF6A09E667F3BCE:C0257CD0E702681F 3F06A09E667F3BCD:C02419ECB712C480
        3F06A09E667F3BCE:C02419ECB712C480 3F16A09E667F3BCD:C022B708872320E1 3F16A09E667F3BCE:C022B708872320E1
        3F26A09E667F3BCD:C021542457337D42 3F26A09E667F3BCE:C021542457337D42 3F36A09E667F3BCD:C01FE2804E87B348
        3F36A09E667F3BCE:C01FE2804E87B348 3F46A09E667F3BCD:C01D1CB7EEA86C0A 3F46A09E667F3BCE:C01D1CB7EEA86C0A
        3F56A09E667F3BCD:C01A56EF8EC924CC 3F56A09E667F3BCE:C01A56EF8EC924CC 3F66A09E667F3BCD:C01791272EE9DD8E
        3F66A09E667F3BCE:C01791272EE9DD8E 3F76A09E667F3BCD:C014CB5ECF0A9650 3F76A09E667F3BCE:C014CB5ECF0A9650
        3F86A09E667F3BCD:C01205966F2B4F12 3F86A09E667F3BCE:C01205966F2B4F12 3F96A09E667F3BCD:C00E7F9C1E980FA9
        3F96A09E667F3BCE:C00E7F9C1E980FA8 3FA6A09E667F3BCD:C008F40B5ED9812D 3FA6A09E667F3BCE:C008F40B5ED9812C
        3FB6A09E667F3BCD:C003687A9F1AF2B1 3FB6A09E667F3BCE:C003687A9F1AF2B0 3FC6A09E667F3BCD:BFFBB9D3BEB8C86B
        3FC6A09E667F3BCE:BFFBB9D3BEB8C86A 3FD6A09E667F3BCD:BFF0A2B23F3BAB73 3FD6A09E667F3BCE:BFF0A2B23F3BAB73
        3FE6A09E667F3BCD:BFD62E42FEFA39ED 3FE6A09E667F3BCE:BFD62E42FEFA39EB 3FF6A09E667F3BCD:3FD62E42FEFA39F1
        3FF6A09E667F3BCE:3FD62E42FEFA39F3 4006A09E667F3BCD:3FF0A2B23F3BAB74 4006A09E667F3BCE:3FF0A2B23F3BAB74
        4016A09E667F3BCD:3FFBB9D3BEB8C86B 4016A09E667F3BCE:3FFBB9D3BEB8C86C 4026A09E667F3BCD:4003687A9F1AF2B1
        4026A09E667F3BCE:4003687A9F1AF2B2 3DFFFFFFFFFFFFFF:C0357CD0E7026820 3E00000000000000:C0357CD0E7026820
        3E0FFFFFFFFFFFFF:C034CB5ECF0A9650 3E10000000000000:C034CB5ECF0A9650 3E1FFFFFFFFFFFFF:C03419ECB712C481
        3E20000000000000:C03419ECB712C481 3E2FFFFFFFFFFFFF:C033687A9F1AF2B1 3E30000000000000:C033687A9F1AF2B1
        3E3FFFFFFFFFFFFF:C032B708872320E2 3E40000000000000:C032B708872320E2 3E4FFFFFFFFFFFFF:C03205966F2B4F12
        3E50000000000000:C03205966F2B4F12 3E5FFFFFFFFFFFFF:C031542457337D43 3E60000000000000:C031542457337D43
        3E6FFFFFFFFFFFFF:C030A2B23F3BAB73 3E70000000000000:C030A2B23F3BAB73 3E7FFFFFFFFFFFFF:C02FE2804E87B348
        3E80000000000000:C02FE2804E87B348 3E8FFFFFFFFFFFFF:C02E7F9C1E980FA9 3E90000000000000:C02E7F9C1E980FA9
        3E9FFFFFFFFFFFFF:C02D1CB7EEA86C0A 3EA0000000000000:C02D1CB7EEA86C0A 3EAFFFFFFFFFFFFF:C02BB9D3BEB8C86B
        3EB0000000000000:C02BB9D3BEB8C86B 3EBFFFFFFFFFFFFF:C02A56EF8EC924CC 3EC0000000000000:C02A56EF8EC924CC
        3ECFFFFFFFFFFFFF:C028F40B5ED9812D 3ED0000000000000:C028F40B5ED9812D 3EDFFFFFFFFFFFFF:C02791272EE9DD8E
        3EE0000000000000:C02791272EE9DD8E 3EEFFFFFFFFFFFFF:C0262E42FEFA39EF 3EF0000000000000:C0262E42FEFA39EF
        3EFFFFFFFFFFFFFF:C024CB5ECF0A9650 3F00000000000000:C024CB5ECF0A9650 3F0FFFFFFFFFFFFF:C023687A9F1AF2B1
        3F10000000000000:C023687A9F1AF2B1 3F1FFFFFFFFFFFFF:C02205966F2B4F12 3F20000000000000:C02205966F2B4F12
        3F2FFFFFFFFFFFFF:C020A2B23F3BAB73 3F30000000000000:C020A2B23F3BAB73 3F3FFFFFFFFFFFFF:C01E7F9C1E980FA9
        3F40000000000000:C01E7F9C1E980FA9 3F4FFFFFFFFFFFFF:C01BB9D3BEB8C86B 3F50000000000000:C01BB9D3BEB8C86B
        3F5FFFFFFFFFFFFF:C018F40B5ED9812D 3F60000000000000:C018F40B5ED9812D 3F6FFFFFFFFFFFFF:C0162E42FEFA39EF
        3F70000000000000:C0162E42FEFA39EF 3F7FFFFFFFFFFFFF:C013687A9F1AF2B1 3F80000000000000:C013687A9F1AF2B1
        3F8FFFFFFFFFFFFF:C010A2B23F3BAB73 3F90000000000000:C010A2B23F3BAB73 3F9FFFFFFFFFFFFF:C00BB9D3BEB8C86B
        3FA0000000000000:C00BB9D3BEB8C86B 3FAFFFFFFFFFFFFF:C0062E42FEFA39EF 3FB0000000000000:C0062E42FEFA39EF
        3FBFFFFFFFFFFFFF:C000A2B23F3BAB73 3FC0000000000000:C000A2B23F3BAB73 3FCFFFFFFFFFFFFF:BFF62E42FEFA39EF
        3FD0000000000000:BFF62E42FEFA39EF 3FDFFFFFFFFFFFFF:BFE62E42FEFA39F0 3FE0000000000000:BFE62E42FEFA39EF
        3FEFFFFFFFFFFFFF:BCA0000000000000 3FF0000000000000:0000000000000000 3FFFFFFFFFFFFFFF:3FE62E42FEFA39EE
        4000000000000000:3FE62E42FEFA39EF 400FFFFFFFFFFFFF:3FF62E42FEFA39EF 4010000000000000:3FF62E42FEFA39EF
        401FFFFFFFFFFFFF:4000A2B23F3BAB73 4020000000000000:4000A2B23F3BAB73 402FFFFFFFFFFFFF:40062E42FEFA39EF
        4030000000000000:40062E42FEFA39EF 3E69E3779B97F4A8:C030D8F3A47868EA 3ED3C6EF372FE950:C02887889460063E
        3F4DAA66D2C7DDF8:C01C07644AD92047 3FB78DDE6E5FD2A0:C003164549F116EB 4021715609F7C748:40015381EA4F34B7
        3E5B54CDA58FBBF0:C0317C83ACEA398A 3EC538454127B098:C029C65FDCF22506 3F3F1BBCDCBFA540:C01E9C8C351CF173
        3FA8FF34785799E8:C0082815E7FA3E57 4012E2AC13EF8E90:3FF8D56373D3F69D 3E4CC623AF878338:C03220CA92B872C3
        3EB6A99B4B1F77E0:C02B07966FD5FE7B 3F208D12E6B76C88:C021F44012AC6630 3F9A708A824F6130:C00D40BBE8E811FE
        400454021DE755D8:3FEDD7937B8FE533 3E3E3779B97F4A80:C032C5B66F64BA4B 3EA81AF155173F28:C02C4AE149DAD996
        3F11FE68F0AF33D0:C0232C59CCD557B1 3F8BE1E08C472878:C0112FBEA85CC38A 3FF5C55827DF1D20:3FD3B6043D8B615B
        3E2FA8CFC37711C8:C0336B37DE056B89 3E998C475F0F0670:C02D90027FC33326 3F036FBEFAA6FB18:C02467C0DC50054D
        3F7D5336963EEFC0:C013C1DE273ADA1D
        """;
}

