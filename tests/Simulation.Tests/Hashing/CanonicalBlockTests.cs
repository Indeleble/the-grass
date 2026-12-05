using System;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Hashing;

public sealed class CanonicalBlockTests
{
    private enum Stage : byte
    {
        Seed = 1,
        Grown = 200,
    }

    [Fact]
    public void WriteBlock_PrimitiveColumns_WritesTheSameBytesAsFieldByField()
    {
        long[] longs = [long.MinValue, -1, 0, long.MaxValue];
        int[] ints = [int.MinValue, -1, 0, int.MaxValue];
        byte[] bytes = [0, 1, 255];
        bool[] bools = [true, false, true];
        double[] doubles = [double.MinValue, -0.0, 0.0, double.Epsilon, double.MaxValue];
        Int128[] wides = [Int128.MinValue, -1, 0, Int128.MaxValue];
        var block = new CanonicalWriter();

        block.WriteBlock<long>(longs);
        block.WriteBlock<int>(ints);
        block.WriteBlock<byte>(bytes);
        block.WriteBlock<bool>(bools);
        block.WriteBlock<double>(doubles);
        block.WriteBlock<Int128>(wides);

        var fields = new CanonicalWriter();
        Array.ForEach(longs, fields.Write);
        Array.ForEach(ints, fields.Write);
        Array.ForEach(bytes, fields.Write);
        Array.ForEach(bools, fields.Write);
        Array.ForEach(doubles, fields.Write);
        Array.ForEach(wides, fields.Write);
        Assert.Equal(fields.WrittenBytes.ToArray(), block.WrittenBytes.ToArray());
    }

    [Fact]
    public void WriteBlock_EnumColumn_WritesItsUnderlyingValues()
    {
        var writer = new CanonicalWriter();

        writer.WriteBlock<Stage>([Stage.Grown, Stage.Seed]);

        Assert.Equal<byte>([200, 1], writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void WriteBlock_StructWithoutPadding_WritesTheSameBytesAsFieldByField()
    {
        Packed[] rows =
        [
            new(new Inner(1, 2), -0.0, 3, 4),
            new(new Inner(int.MinValue, int.MaxValue), 2.5, long.MaxValue, -1),
        ];
        var block = new CanonicalWriter();

        block.WriteBlock<Packed>(rows);

        var fields = new CanonicalWriter();
        foreach (var row in rows)
        {
            fields.Write(row.Pair.Low);
            fields.Write(row.Pair.High);
            fields.Write(row.Share);
            fields.Write(row.Amount);
            fields.Write(row.Since);
        }

        Assert.Equal(fields.WrittenBytes.ToArray(), block.WrittenBytes.ToArray());
    }

    [Fact]
    public void WriteBlock_StructWithPaddingBetweenFields_Throws() => AssertRejected(new PaddedBetween(1, 2));

    [Fact]
    public void WriteBlock_StructWithPaddingAtTheEnd_Throws() => AssertRejected(new PaddedAtTheEnd(1, 2));

    [Fact]
    public void WriteBlock_StructHoldingAPaddedStruct_Throws() =>
        AssertRejected(new Holder(new PaddedAtTheEnd(1, 2)));

    // Without a fixed order of fields in memory the bytes would be the runtime's choice.
    [Fact]
    public void WriteBlock_StructWithAutomaticLayout_Throws() => AssertRejected(new Reorderable(1, 2));

    // The canonical writer has no single-precision or platform-sized field to match.
    [Fact]
    public void WriteBlock_TypesWithoutACanonicalForm_Throw()
    {
        AssertRejected(1f);
        AssertRejected((nint)1);
        AssertRejected(new Sized(1f, 2));
    }

    [Fact]
    public void WriteBlock_RejectedType_ThrowsEvenWithoutRows()
    {
        var writer = new CanonicalWriter();

        Assert.Throws<InvalidOperationException>(() => writer.WriteBlock<PaddedBetween>([]));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void WriteBlock_DoubleColumnWithANonFiniteValue_ThrowsAndWritesNothing(double value)
    {
        var writer = new CanonicalWriter();

        var error = Assert.Throws<ArgumentException>(() => writer.WriteBlock<double>([1.0, value]));

        Assert.Equal("values", error.ParamName);
        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void WriteBlock_StructWithANonFiniteField_ThrowsAndWritesNothing(double value)
    {
        Packed[] rows = [new(new Inner(1, 2), 1.0, 3, 4), new(new Inner(1, 2), value, 3, 4)];
        var writer = new CanonicalWriter();

        Assert.Throws<ArgumentException>(() => writer.WriteBlock<Packed>(rows));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void WriteBlock_NonFiniteFieldInANestedStruct_Throws()
    {
        Nested[] rows = [new(7, new TwoDoubles(1.0, double.NaN))];
        var writer = new CanonicalWriter();

        Assert.Throws<ArgumentException>(() => writer.WriteBlock<Nested>(rows));
    }

    [Fact]
    public void WriteBlock_NoRows_WritesNothing()
    {
        var writer = new CanonicalWriter();

        writer.WriteBlock<double>([]);

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    private static void AssertRejected<T>(T value)
        where T : unmanaged
    {
        var writer = new CanonicalWriter();

        Assert.Throws<InvalidOperationException>(() => writer.WriteBlock<T>([value]));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    private readonly record struct Inner(int Low, int High);

    private readonly record struct Packed(Inner Pair, double Share, long Amount, long Since);

    private readonly record struct PaddedBetween(int Small, long Large);

    private readonly record struct PaddedAtTheEnd(long Large, int Small);

    private readonly record struct Holder(PaddedAtTheEnd Inside);

    private readonly record struct TwoDoubles(double First, double Second);

    private readonly record struct Nested(long Id, TwoDoubles Values);

    private readonly record struct Sized(float Value, int Rest);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Reorderable(long Large, long Other);
}
