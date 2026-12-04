using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class DetMathPowAndConversionTests
{
    // Edges of the first domain of Log; the frozen sample of the real power is built on them.
    private const double LogMin = 1.0 / 4294967296.0; // 2^-32
    private const double LogMax = 22.18070977791825; // 32 ln 2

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
        DetMathVectors.AssertFrozen(PowVectors(), DetMathPowGoldenVectors.Pow);
    }

    [Fact]
    public void Sqrt_GoldenVectors_AreBitIdentical()
    {
        DetMathVectors.AssertFrozen(SqrtVectors(), DetMathPowGoldenVectors.Sqrt);
    }

    private static IEnumerable<string> PowVectors() => PowArguments().Select(
        p => $"{DetMathVectors.Hex(p.Base)}:{DetMathVectors.Hex(p.Exponent)}:{DetMathVectors.Hex(DetMath.Pow(p.Base, p.Exponent))}");

    private static IEnumerable<string> SqrtVectors() =>
        SqrtArguments().Select(x => $"{DetMathVectors.Hex(x)}:{DetMathVectors.Hex(DetMath.Sqrt(x))}");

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

    // Base ten squared is outside the domain of the real power (2 ln 10 > 4), not of the integer one.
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

/// <summary>
/// Golden vectors of ADR-0004 D7, as bits of double: "base:exponent:result" and "argument:result". Frozen after the
/// error tests passed. A changed bit needs a new <c>DetMath.Version</c> and the user's approval.
/// </summary>
file static class DetMathPowGoldenVectors
{
    public const string Pow = """
        3DF0000000000000:0000000000000000:3FF0000000000000 3DF0000000000000:3FECCCCCCCCCCCCD:3E22611186BAE67A 3DF0000000000000:BFB70A3D70A3D70A:401D722D5F33BDBF
        40362E42FEFA39EF:3FE3333333333333:4019AED72999C030 40362E42FEFA39EF:C01999999999999A:3E24E17BD45380DF 3FF0000000000000:7E37E43C8800759C:3FF0000000000000
        3FF0000000000001:3FE0000000000000:3FF0000000000000 4000000000000000:3FE0000000000000:3FF6A09E667F3BCC 4000000000000000:4000000000000000:4010000000000000
        4010000000000000:BFE0000000000000:3FE0000000000000 3FE0000000000000:403C000000000000:3E30000000000005 401C000000000000:3FF0000000000000:401BFFFFFFFFFFFF
        3FC9E3779B97F4A8:40205B7A86C0D14C:3EC1A790000178C4 4013C6EF372FE950:BFB8BE94DCBD2794:3FEB6B63D37AF961 3FADAA66D2C7DDF8:4006DB0C2EEC0C72:3F3328C1EEE6F4EF
        3FF78DDE6E5FD2A0:C044D7D6181BE61B:3E7AC65754EDF786 3F81715609F7C748:3FE583174E67A827:3FA4CAC83B8B6E74 3FDB54CDA58FBBF0:402A4BADFC45D117:3EED0E868F4B2158
        402538454127B098:3FE770D98922468B:4016906F3055A358 3FBF1BBCDCBFA540:4007BBE6B81FD06F:3F5F887FCC73C264 4008FF34785799E8:C028FDA21F8249D3:3EA6089C89A5C6C5
        3F92E2AC13EF8E90:3FD524CD3CE70B58:3FD11C40AF6C602B 3FECC623AF878338:4055E28162EF671E:3F17E95A0AFC573E 3F76A99B4B1F77E0:400A9BA3B3B91AB6:3E60B54234A8DB20
        3FC08D12E6B76C88:400115A305E69B1C:3F89F310907A66CA 401A708A824F6130:C01A29219B6F8753:3ED221CD706D4431 3FA454021DE755D8:BFC66DFDAE85579F:3FFC293E1065D584
        3FFE3779B97F4A80:C02755552B6921F7:3F43AD6A763F543F 3F881AF155173F28:400BBC4D994251A3:3E8B7FBAC5AF44D4 3FD1FE68F0AF33D0:3FFF525676AF4437:3FB55ABF299FBDE6
        402BE1E08C472878:C00FC7BDE8DF717D:3EFDD7B6E45DF944 3FB5C55827DF1D20:401DF1B12480113E:3E44DA34A4E250B0 400FA8CFC37711C8:C01016EF04AD7A4F:3F70316AE1987866
        3F998C475F0F0670:400D4BDB8014DC50:3EB6A12C1DF769E6 3FE36FBEFAA6FB18:3FF33BF290BFDD48:3FE192B98B24FD7B 3F7D5336963EEFC0:3FFBCD1D1A0DCBE9:3F288EEA443E21BE
        3FC736AE31D6E468:402367D7A3B5C589:3E7128F1EEF1AC11 40111A25CD6ED910:C004170F91B9CD95:3F9AA6BD20983EE3 3FAAFD9D6906CDC0:400F9ED79CE1004E:3EE29F59448A45E0
        3FF4E115049EC260:4013506757EC933F:400CEC3AD71603AF 3F8EC48CA036B700:3FF986ECF65C64DD:3F5435A98434BF11 3FD8A8043BCEABB0:402EC85861F25185:3E9C3E21D77BCD1E
        40228B7BD766A060:BFE959065E9E4AFA:3FC5EE9AE724E022 3FBC6EF372FE9500:4011BDCB08D23A81:3F0EA658414E2F27 4006526B0E9689A0:C031475E927B6169:3E556A965DC11CA9
        3F9035E2AA2E7E50:3FF29384237626E6:3F80A189BDCBCB91 3FEA195A45C67300:404F6388FB2EBF9F:3EC73DDC07043DD7 3F73FCD1E15E67A0:BF972D40AAC23F14:3FF20C66B3CD6FC9
        3FCDE0497CF65C40:40159DAA77A5F46A:3F3938F4D9C1673C 4017C3C1188E50F0:C021C8FE2B5EF730:3E819FC2AC736C8C 3FA1A738B42645A0:3FEBD4FB72683DEE:3FAB5F45C0CB8E84
        3FFB8AB04FBE3A40:C034176109322733:3EF3204A60BE707E 3F856E27EB562EE0:40109341A18AAB31:3E3ABA8232DA5B06 3FDF519F86EE2390:4020BAD0A02AB09A:3F64C197F0A60F70
        4029351722861840:C01609C8DA20AB41:3EAD01AF422BB434 3FB3188EBE1E0CE0:3FD9BF410BDC0478:3FD686766A044AFA 400CFC0659B60180:C01C0CCF989AA80A:3F1F7A90537317F2
        3F96DF7DF54DF630:4011E6095CDC008E:3E65FEDFC97E734D 3FE0C2F590E5EAE0:4019524ACA84C97B:3F9114B0EC86D170 3F7AA66D2C7DDF80:40033037DFDAD38F:3ED7DEC8D6D4B92B
        """;

    public const string Sqrt = """
        8000000000000000:8000000000000000 0000000000000000:0000000000000000 0000000000000001:1E60000000000000
        0010000000000000:2000000000000000 3FD0000000000000:3FE0000000000000 3FEFFFFFFFFFFFFF:3FEFFFFFFFFFFFFF
        3FF0000000000000:3FF0000000000000 3FF0000000000001:3FF0000000000000 4000000000000000:3FF6A09E667F3BCD
        4010000000000000:4000000000000000 7FEFFFFFFFFFFFFF:5FEFFFFFFFFFFFFF 06A9E3779B97F4A8:234CC8532AF1B6FC
        0BD3C6EF372FE950:25E1C9E00DE9CC05 110DAA66D2C7DDF8:287ECF8B11B69227 16378DDE6E5FD2A0:2B1369BE242FB13B
        1B61715609F7C748:2DA7A02498ECFC2B 209B54CDA58FBBF0:3044E966C0EA1567 25C538454127B098:32DA0EEB42CC13F0
        2AFF1BBCDCBFA540:35764F5880528561 3028FF34785799E8:380C4852DCED1085 3552E2AC13EF8E90:3AA16209200FCF54
        3A8CC623AF878338:3D3E581A32DADC05 3FB6A99B4B1F77E0:3FD30AC5123B853B 44E08D12E6B76C88:426703875013A477
        4A1A708A824F6130:4504915A6A37B3F3 4F4454021DE755D8:479981428D4DDCA6 547E3779B97F4A80:4A35FCE63A0FD5EF
        59A81AF155173F28:4CCBC604BA6A75D8 5ED1FE68F0AF33D0:4F60F7B6E4D5A64E 640BE1E08C472878:51FDDECBC8AA933D
        6935C55827DF1D20:5492A9E8D034157F 6E6FA8CFC37711C8:572FD44A072FC9FA 73998C475F0F0670:59C437CEAFDCCCF8
        78C36FBEFAA6FB18:5C58F075655AA88B 7DFD5336963EEFC0:5EF5A93A2DDC689D
        """;
}
