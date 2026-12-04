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

    [Fact]
    public void Sin_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(Vectors(DetMath.Sin), DetMathTrigGoldenVectors.Sin);
    }

    [Fact]
    public void Cos_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(Vectors(DetMath.Cos), DetMathTrigGoldenVectors.Cos);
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

    private static IEnumerable<string> Vectors(Func<double, double> function) =>
        GoldenArguments().Select(x => $"{DetMathVectors.Hex(x)}:{DetMathVectors.Hex(function(x))}");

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

/// <summary>
/// Golden vectors of ADR-0004 D7, as "argument:result" bits of double. Frozen after the error tests passed. A result
/// that changes by one bit changes saved games: it needs a new <c>DetMath.Version</c> and the user's approval.
/// </summary>
file static class DetMathTrigGoldenVectors
{
    public const string Sin = """
        8000000000000000:0000000000000000 0000000000000000:0000000000000000 0000000000000001:0000000000000001
        3E45798EE2308C3A:3E45798EE2308C3A 3FF0000000000000:3FEAED548F090CEE 401921FB54442D17:BCD469898CC40000
        401921FB54442D18:BCB1A62633100000 3FF921FB54442D17:3FF0000000000000 3FF921FB54442D18:3FF0000000000000
        3FF921FB54442D19:3FF0000000000000 400921FB54442D17:3CC469898CC40000 400921FB54442D18:3CA1A62633100000
        400921FB54442D19:BCB72CECE6780000 4012D97C7F3321D1:BFF0000000000000 4012D97C7F3321D2:BFF0000000000000
        4012D97C7F3321D3:BFF0000000000000 3FE921FB54442D14:3FE6A09E667F3BC9 3FE921FB54442D1C:3FE6A09E667F3BCF
        4002D97C7F3321CE:3FE6A09E667F3BD9 4002D97C7F3321D6:3FE6A09E667F3BC2 400F6A7A2955385A:BFE6A09E667F3BC1
        400F6A7A29553862:BFE6A09E667F3BD6 4015FDBBE9BBA771:BFE6A09E667F3BE4 4015FDBBE9BBA779:BFE6A09E667F3BB7
        400F10D6BC8E0E35:BFE59D9DD253CC11 3FF7BB6DA1278476:3FEFE0A21737932B 40157746C690E838:BFE9652D671C1FAA
        4007BB6DA1278476:3FC64B981A3760A2 3FE22136D4B4E1EC:3FE12CE04F1C06C4 4011CC9238DDA358:BFEEE7234CB65772
        4000660485C0FAB6:3FEC65FA3F8FD681 4017BB6DA1278476:BFD5F4584D379BBE 400C43BB5654BCF0:BFD86B6B91FEA8FF
        3FF22136D4B4E1EC:3FECFBC670EFC44F 401410B913743F96:BFEE88833177A61A 4004EE523AEE3331:3FE00B87E96B82F9
        3FCBB324EF3E7360:3FCB7BED1EC624E6 4010660485C0FAB6:BFEA2D9142FC318B 3FFB31D23F0F52E2:3FEFBC12ACCEA637
        401654DFEE0ADBD3:BFE49F4F476FBD98 4009769FF01B6BAC:BFA5279C3084E457 3FE90E0010847EC4:3FE69278F453D6FF
        4012AA2B605796F3:BFEFF74182F05A85 40022136D4B4E1EC:3FE891AF18CBAED0 40189906C8A17811:BFC111839BB9ADB3
        400DFEEDA548A426:BFE246B64D709AF2 3FF5979B729CB058:3FEF38407EE0EB69 4014EE523AEE3331:BFEBC3C3792AD675
        """;

    public const string Cos = """
        8000000000000000:3FF0000000000000 0000000000000000:3FF0000000000000 0000000000000001:3FF0000000000000
        3E45798EE2308C3A:3FF0000000000000 3FF0000000000000:3FE14A280FB5068C 401921FB54442D17:3FF0000000000000
        401921FB54442D18:3FF0000000000000 3FF921FB54442D17:3CB469898CC40000 3FF921FB54442D18:3C91A62633100000
        3FF921FB54442D19:BCA72CECE6780000 400921FB54442D17:BFF0000000000000 400921FB54442D18:BFF0000000000000
        400921FB54442D19:BFF0000000000000 4012D97C7F3321D1:BCD34F2729940000 4012D97C7F3321D2:BCAA79394CA00000
        4012D97C7F3321D3:3CC961B1ACD80000 3FE921FB54442D14:3FE6A09E667F3BD0 3FE921FB54442D1C:3FE6A09E667F3BCA
        4002D97C7F3321CE:BFE6A09E667F3BC1 4002D97C7F3321D6:BFE6A09E667F3BD8 400F6A7A2955385A:BFE6A09E667F3BD9
        400F6A7A29553862:BFE6A09E667F3BC3 4015FDBBE9BBA771:3FE6A09E667F3BB5 4015FDBBE9BBA779:3FE6A09E667F3BE2
        400F10D6BC8E0E35:BFE798869E0DE834 3FF7BB6DA1278476:3FB66188447D0A72 40157746C690E838:3FE37854C630A16A
        4007BB6DA1278476:BFEF82C5DAEB84A7 3FE22136D4B4E1EC:3FEB000B1AA17982 4011CC9238DDA358:BFD09D5B5FDCF92F
        4000660485C0FAB6:BFDD7F802D68FF75 4017BB6DA1278476:3FEE0EEB8904BFCD 400C43BB5654BCF0:BFED943D21BA12E2
        3FF22136D4B4E1EC:3FDB204AF3D15DC4 401410B913743F96:3FD327778280B7F9 4004EE523AEE3331:BFEBAFCF6B40BA19
        3FCBB324EF3E7360:3FEF40ED8D50E997 4010660485C0FAB6:BFE26775D523EA04 3FFB31D23F0F52E2:BFC07309CCEFC0D6
        401654DFEE0ADBD3:3FE878012B8CE50E 4009769FF01B6BAC:BFEFF901253C7075 3FE90E0010847EC4:3FE6AEBB061C083E
        4012AA2B605796F3:BFA7A667BB566E2D 40022136D4B4E1EC:BFE480B076FBC010 40189906C8A17811:3FEFB6D7337827C5
        400DFEEDA548A426:BFEA4478B3FD5B8E 3FF5979B729CB058:3FCC17F72B7F4BB1 4014EE523AEE3331:3FDFD1CFBB8B0BEA
        """;
}
