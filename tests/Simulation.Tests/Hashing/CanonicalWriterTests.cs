using System;
using System.Globalization;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Hashing;

public class CanonicalWriterTests
{
    // Golden vectors computed with an independent xxHash64 written from the public specification,
    // checked there against the official sanity vectors of XxHash64Tests.
    private const string GoldenPrefix =
        "0807060504030201" // long 0x0102030405060708
        + "FEFFFFFFFFFFFFFF" // long -2
        + "FDFFFFFF" // int -3
        + "AB" // byte
        + "0100" // true, false
        + "28272625242322211817161514131211" // Int128, low half first
        + "000000000000F83F"; // double 1.5

    private const string GoldenSuffix =
        "0400000061C3B16F" // "año": 4 UTF-8 bytes
        + "00000000" // empty text
        + "03000000" // count 3
        + "090807"; // raw bytes, no length

    [Theory]
    [InlineData(-0.0, "0000000000000080", 0x29C37C9E193D98C4UL)]
    [InlineData(0.0, "0000000000000000", 0x96EFC0D8E3E1DA47UL)]
    public void FixedSequence_MatchesGoldenBytesAndHash(double zero, string zeroBytes, ulong hash)
    {
        var writer = new CanonicalWriter();

        WriteGoldenSequence(writer, zero);

        Assert.Equal(GoldenPrefix + zeroBytes + GoldenSuffix, Hex(writer));
        Assert.Equal(hash, writer.ComputeHash());
    }

    [Theory]
    [InlineData("tr-TR")]
    [InlineData("es-ES")]
    [InlineData("ar-SA")]
    public void FixedSequence_UnderAnotherCulture_MatchesGoldenHash(string cultureName)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            var writer = new CanonicalWriter();

            WriteGoldenSequence(writer, -0.0);

            Assert.Equal(0x29C37C9E193D98C4UL, writer.ComputeHash());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Write_NegativeInt128_WritesTwosComplementHalves()
    {
        var writer = new CanonicalWriter();

        writer.Write(-(Int128.One << 64));

        Assert.Equal("0000000000000000FFFFFFFFFFFFFFFF", Hex(writer));
    }

    [Theory]
    [InlineData(long.MinValue, "0000000000000080")]
    [InlineData(long.MaxValue, "FFFFFFFFFFFFFF7F")]
    public void Write_LongAtItsLimits_WritesEightBytes(long value, string expected)
    {
        var writer = new CanonicalWriter();

        writer.Write(value);

        Assert.Equal(expected, Hex(writer));
    }

    [Theory]
    [InlineData(double.MaxValue, "FFFFFFFFFFFFEF7F")]
    [InlineData(double.Epsilon, "0100000000000000")]
    public void Write_ExtremeFiniteDouble_WritesItsBits(double value, string expected)
    {
        var writer = new CanonicalWriter();

        writer.Write(value);

        Assert.Equal(expected, Hex(writer));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Write_NonFiniteDouble_ThrowsAndWritesNothing(double value)
    {
        var writer = new CanonicalWriter();

        Assert.Throws<ArgumentException>(() => writer.Write(value));
        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void Write_NullText_ThrowsAndWritesNothing()
    {
        var writer = new CanonicalWriter();

        Assert.Throws<ArgumentNullException>(() => writer.Write((string)null!));
        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void Write_TextWithUnpairedSurrogate_ThrowsAndWritesNothing()
    {
        var writer = new CanonicalWriter();

        Assert.ThrowsAny<ArgumentException>(() => writer.Write("a\uD800"));
        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void Write_EmptyText_WritesLengthZero()
    {
        var writer = new CanonicalWriter();

        writer.Write(string.Empty);

        Assert.Equal("00000000", Hex(writer));
    }

    [Theory]
    [InlineData(0, "00000000")]
    [InlineData(int.MaxValue, "FFFFFF7F")]
    public void WriteCount_NonNegative_WritesAnInt(int count, string expected)
    {
        var writer = new CanonicalWriter();

        writer.WriteCount(count);

        Assert.Equal(expected, Hex(writer));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void WriteCount_Negative_ThrowsAndWritesNothing(int count)
    {
        var writer = new CanonicalWriter();

        Assert.Throws<ArgumentOutOfRangeException>(() => writer.WriteCount(count));
        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void Reset_AfterWriting_LeavesAnEmptyWriter()
    {
        var writer = new CanonicalWriter();
        writer.Write(7L);

        writer.Reset();
        writer.Write((byte)1);

        Assert.Equal("01", Hex(writer));
    }

    private static void WriteGoldenSequence(CanonicalWriter writer, double zero)
    {
        writer.Write(0x0102030405060708L);
        writer.Write(-2L);
        writer.Write(-3);
        writer.Write((byte)0xAB);
        writer.Write(true);
        writer.Write(false);
        writer.Write(new Int128(0x1112131415161718UL, 0x2122232425262728UL));
        writer.Write(1.5);
        writer.Write(zero);
        writer.Write("año");
        writer.Write(string.Empty);
        writer.WriteCount(3);
        writer.Write(new byte[] { 9, 8, 7 }.AsSpan());
    }

    private static string Hex(CanonicalWriter writer) => Convert.ToHexString(writer.WrittenBytes);
}
