using System;
using System.IO;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Hashing;

// Only what the command codecs need (comandos 013); the limit values and the rest of the rejections are of
// guardado-y-carga 001.
public class CanonicalReaderTests
{
    [Fact]
    public void Read_WhatTheWriterWrote_GivesTheSameValuesInOrder()
    {
        var writer = new CanonicalWriter();
        writer.Write(-5L);
        writer.Write(7);
        writer.Write((byte)3);
        writer.Write(true);
        writer.Write((Int128)long.MaxValue * 4);
        writer.Write(0.5);
        writer.Write("río");
        writer.Write([1, 2, 3]);
        writer.WriteCount(2);
        writer.Write([4, 5]); // the elements: a count never exceeds the bytes behind it
        var reader = new CanonicalReader(writer.WrittenBytes.ToArray());
        var bytes = new byte[3];

        Assert.Equal(-5L, reader.ReadInt64());
        Assert.Equal(7, reader.ReadInt32());
        Assert.Equal(3, reader.ReadByte());
        Assert.True(reader.ReadBoolean());
        Assert.Equal((Int128)long.MaxValue * 4, reader.ReadInt128());
        Assert.Equal(0.5, reader.ReadDouble());
        Assert.Equal("río", reader.ReadString());
        reader.ReadBytes(bytes);
        Assert.Equal([1, 2, 3], bytes);
        Assert.Equal(2, reader.ReadCount());
    }

    [Fact]
    public void ReadInt64_WithFewerBytesLeft_IsInvalidData()
    {
        var reader = new CanonicalReader(new byte[7]);

        Assert.Throws<InvalidDataException>(() => reader.ReadInt64());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void ReadString_WithALengthThatDoesNotFit_IsInvalidData(int length)
    {
        var writer = new CanonicalWriter();
        writer.Write(length);
        writer.Write([65, 66]);
        var reader = new CanonicalReader(writer.WrittenBytes.ToArray());

        Assert.Throws<InvalidDataException>(() => reader.ReadString());
    }

    [Fact]
    public void ReadCount_Negative_IsInvalidData()
    {
        var writer = new CanonicalWriter();
        writer.Write(-1);
        var reader = new CanonicalReader(writer.WrittenBytes.ToArray());

        Assert.Throws<InvalidDataException>(() => reader.ReadCount());
    }
}
