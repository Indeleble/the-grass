using System;
using System.Globalization;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Tests.Support;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 001: the limit values of every type and what the reader rejects as corrupt.
public class CanonicalReaderTests
{
    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(long.MaxValue)]
    public void ReadInt64_OfALimitValue_GivesItBack(long value) =>
        Assert.Equal(value, Written(writer => writer.Write(value)).ReadInt64());

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    public void ReadInt32_OfALimitValue_GivesItBack(int value) =>
        Assert.Equal(value, Written(writer => writer.Write(value)).ReadInt32());

    [Theory]
    [InlineData(byte.MinValue)]
    [InlineData(byte.MaxValue)]
    public void ReadByte_OfALimitValue_GivesItBack(byte value) =>
        Assert.Equal(value, Written(writer => writer.Write(value)).ReadByte());

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadBoolean_OfBothValues_GivesThemBack(bool value) =>
        Assert.Equal(value, Written(writer => writer.Write(value)).ReadBoolean());

    [Fact]
    public void ReadInt128_OfALimitValue_GivesItBack()
    {
        Int128[] values = [Int128.MinValue, -1, 0, ulong.MaxValue, (Int128)ulong.MaxValue + 1, Int128.MaxValue];
        var reader = Written(writer => Array.ForEach(values, writer.Write));

        Assert.Equal(values, values.Select(_ => reader.ReadInt128()).ToArray());
    }

    [Fact]
    public void ReadDouble_OfALimitValue_GivesTheSameBits()
    {
        double[] values = [double.MinValue, -0.0, 0.0, double.Epsilon, 0.1, double.MaxValue];
        var reader = Written(writer => Array.ForEach(values, writer.Write));

        Assert.Equal(
            values.Select(BitConverter.DoubleToInt64Bits).ToArray(),
            values.Select(_ => BitConverter.DoubleToInt64Bits(reader.ReadDouble())).ToArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("\0")]
    [InlineData("﻿bom")]
    [InlineData("río \U0001F33E ￿")]
    public void ReadString_OfALimitText_GivesItBack(string value) =>
        Assert.Equal(value, Written(writer => writer.Write(value)).ReadString());

    [Fact]
    public void ReadString_OfALongText_GivesItBack()
    {
        var value = new string('ñ', 100_000);

        Assert.Equal(value, Written(writer => writer.Write(value)).ReadString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4_096)]
    public void ReadBytes_OfAnyLength_GivesThemBack(int length)
    {
        var value = Enumerable.Range(0, length).Select(index => (byte)index).ToArray();
        var read = new byte[length];

        Written(writer => writer.Write(value)).ReadBytes(read);

        Assert.Equal(value, read);
    }

    // The boundary of CA-GUA001-3: as many elements as bytes left still fit.
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void ReadCount_NotAboveTheBytesLeft_GivesIt(int count)
    {
        var reader = Written(writer =>
        {
            writer.WriteCount(count);
            writer.Write(new byte[count]);
        });

        Assert.Equal(count, reader.ReadCount());
    }

    [Theory]
    [InlineData(4)]
    [InlineData(int.MaxValue)]
    public void ReadCount_AboveTheBytesLeft_IsInvalidData(int count)
    {
        var reader = Written(writer =>
        {
            writer.WriteCount(count);
            writer.Write(new byte[3]);
        });

        Assert.Throws<InvalidDataException>(() => reader.ReadCount());
    }

    [Theory]
    [InlineData(0x7FF8000000000000L)] // NaN
    [InlineData(unchecked((long)0xFFF8000000000000UL))] // NaN with the sign bit
    [InlineData(0x7FF0000000000001L)] // signalling NaN
    [InlineData(0x7FF0000000000000L)] // positive infinity
    [InlineData(unchecked((long)0xFFF0000000000000UL))] // negative infinity
    public void ReadDouble_NotFinite_IsInvalidData(long bits)
    {
        var reader = Written(writer => writer.Write(bits));

        Assert.Throws<InvalidDataException>(() => reader.ReadDouble());
    }

    [Theory]
    [InlineData((byte)2)]
    [InlineData(byte.MaxValue)]
    public void ReadBoolean_OtherThanZeroOrOne_IsInvalidData(byte value)
    {
        var reader = Written(writer => writer.Write(value));

        Assert.Throws<InvalidDataException>(() => reader.ReadBoolean());
    }

    [Theory]
    [InlineData(new byte[] { 0xFF })]
    [InlineData(new byte[] { 0x80 })] // continuation byte on its own
    [InlineData(new byte[] { 0x41, 0xC3 })] // cut in the middle of a character
    [InlineData(new byte[] { 0xC0, 0xAF })] // overlong
    [InlineData(new byte[] { 0xED, 0xA0, 0x80 })] // surrogate
    public void ReadString_NotValidUtf8_IsInvalidData(byte[] text)
    {
        var reader = Written(writer =>
        {
            writer.Write(text.Length);
            writer.Write(text);
        });

        Assert.Throws<InvalidDataException>(() => reader.ReadString());
    }

    [Theory]
    [InlineData(sizeof(long) - 1)]
    [InlineData(0)]
    public void Read_PastTheEnd_IsInvalidDataForEveryType(int length)
    {
        var data = new byte[length];

        Assert.Throws<InvalidDataException>(() => new CanonicalReader(data).ReadInt64());
        Assert.Throws<InvalidDataException>(() => new CanonicalReader(data).ReadInt128());
        Assert.Throws<InvalidDataException>(() => new CanonicalReader(data).ReadDouble());
        Assert.Throws<InvalidDataException>(() => new CanonicalReader(data).ReadBytes(new byte[sizeof(long)]));
    }

    [Fact]
    public void Read_FromNoData_IsInvalidDataForTheShortTypes()
    {
        var reader = new CanonicalReader(Array.Empty<byte>());

        Assert.Throws<InvalidDataException>(() => reader.ReadByte());
        Assert.Throws<InvalidDataException>(() => reader.ReadBoolean());
        Assert.Throws<InvalidDataException>(() => reader.ReadInt32());
        Assert.Throws<InvalidDataException>(() => reader.ReadCount());
        // An empty text is written as a length of zero: no data is not an empty text.
        Assert.Throws<InvalidDataException>(() => reader.ReadString());
    }

    [Theory]
    [InlineData("tr-TR")]
    [InlineData("es-ES")]
    public void Read_UnderAnotherCulture_GivesTheSameValues(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var reader = Written(writer =>
            {
                writer.Write(-1234.5);
                writer.Write("ıİ i I");
            });

            Assert.Equal(-1234.5, reader.ReadDouble());
            Assert.Equal("ıİ i I", reader.ReadString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Read_OfTheScalarTypes_AllocatesNothing()
    {
        const int Records = 1_000; // more than the passes of the probe
        var writer = new CanonicalWriter();
        for (var record = 0; record < Records; record++)
        {
            writer.Write((long)record);
            writer.Write(record);
            writer.Write((byte)record);
            writer.Write(true);
            writer.Write((Int128)record);
            writer.Write(0.5);
            writer.WriteCount(0);
        }

        var reader = new CanonicalReader(writer.WrittenBytes.ToArray());

        var allocated = AllocationProbe.SteadyStateBytes(100, _ =>
        {
            reader.ReadInt64();
            reader.ReadInt32();
            reader.ReadByte();
            reader.ReadBoolean();
            reader.ReadInt128();
            reader.ReadDouble();
            reader.ReadCount();
        });

        Assert.Equal(0, allocated);
    }

    private static CanonicalReader Written(Action<CanonicalWriter> write)
    {
        var writer = new CanonicalWriter();
        write(writer);
        return new CanonicalReader(writer.WrittenBytes.ToArray());
    }
}
