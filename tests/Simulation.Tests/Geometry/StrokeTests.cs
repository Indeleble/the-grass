using System;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story geometria-compartida 003: the canonical stroke of lines and arcs and the minimum radius (ADR-0016 D3).
public class StrokeTests
{
    // CA-GEO003-1. A chord of 6 m with a sagitta of 1 m has a radius of exactly 5 m.
    [Theory]
    [InlineData(6_000, 0, 1_000, 5_000, true)]
    [InlineData(6_000, 0, -1_000, 5_000, true)]
    [InlineData(3_600, 4_800, 1_000, 5_000, true)]
    [InlineData(6_000, 0, 1_000, 5_001, false)]
    [InlineData(6_000, 0, 1_001, 5_000, false)]
    [InlineData(6_000, 0, -1_001, 5_000, false)]
    [InlineData(6_000, 0, 999, 5_000, true)]
    [InlineData(5_999, 0, 1_000, 5_000, false)]
    [InlineData(6_001, 0, 1_000, 5_000, true)]
    public void AnArc_IsAdmittedDownToTheExactMinimumRadius(
        int endX, int endZ, int sagittaMm, int minRadiusMm, bool admitted)
    {
        var result = ArcRadius.IsAtLeast(new Mm2(0, 0), new Mm2(endX, endZ), sagittaMm, minRadiusMm);

        Assert.Equal(admitted, result);
    }

    // CA-GEO003-1
    [Theory]
    [InlineData(6_000, 0)]
    [InlineData(1, 1)]
    [InlineData(8_000_000, 8_000_000)]
    public void ALine_IsAdmittedWhateverTheMinimumRadius(int endX, int endZ)
    {
        Assert.True(ArcRadius.IsAtLeast(new Mm2(0, 0), new Mm2(endX, endZ), sagittaMm: 0, int.MaxValue));
    }

    // CA-GEO003-1, no overflow at the ends of the integer range
    [Theory]
    [InlineData(int.MinValue, int.MaxValue, 1, int.MaxValue, true)]
    [InlineData(int.MinValue, int.MaxValue, int.MinValue, int.MaxValue, true)]
    [InlineData(0, 6_000, int.MinValue, 1_000_000_000, true)]
    [InlineData(0, 6_000, int.MinValue, int.MaxValue, false)]
    public void TheMinimumRadius_IsExactForAnyIntegers(
        int from, int to, int sagittaMm, int minRadiusMm, bool admitted)
    {
        var result = ArcRadius.IsAtLeast(new Mm2(from, from), new Mm2(to, from), sagittaMm, minRadiusMm);

        Assert.Equal(admitted, result);
    }

    // CA-GEO003-2
    [Fact]
    public void AStroke_KeepsItsPointsAndPrimitivesInOrder()
    {
        StrokePoint[] points =
        [
            At(0, 0),
            new(new Mm2(6_000, 0), new Anchor(AnchorKind.Node, 7), HeightTenthMm: 12_345),
            new(new Mm2(6_000, 6_000), new Anchor(AnchorKind.Segment, 8)),
        ];
        Primitive[] primitives = [default, new(-1_000)];

        var stroke = new Stroke(points, primitives);

        Assert.Equal(points, stroke.Points.ToArray());
        Assert.Equal(primitives, stroke.Primitives.ToArray());
    }

    // CA-GEO003-2
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    [InlineData(3, 3)]
    public void AStroke_NeedsTwoPointsAndOnePrimitiveFewer(int pointCount, int primitiveCount)
    {
        var points = new StrokePoint[pointCount];
        for (var i = 0; i < pointCount; i++)
        {
            points[i] = At(i * 1_000, 0);
        }

        Assert.Throws<ArgumentException>(() => new Stroke(points, new Primitive[primitiveCount]));
    }

    // CA-GEO003-2, half the chord of 6 m is 3 m
    [Theory]
    [InlineData(3_000)]
    [InlineData(-3_000)]
    public void ASagittaOfHalfTheChord_IsAdmitted(int sagittaMm)
    {
        var stroke = new Stroke([At(0, 0), At(6_000, 0)], [new(sagittaMm)]);

        Assert.Equal(sagittaMm, stroke.Primitives[0].SagittaMm);
    }

    // CA-GEO003-2
    [Theory]
    [InlineData(6_000, 0, 3_001)]
    [InlineData(6_000, 0, -3_001)]
    [InlineData(1, 1, 1)]
    [InlineData(6_000, 0, int.MinValue)]
    public void ASagittaOverHalfTheChord_IsRejected(int endX, int endZ, int sagittaMm)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new Stroke([At(0, 0), At(endX, endZ)], [new(sagittaMm)]));
    }

    // CA-GEO003-2, every primitive is checked, not only the first
    [Fact]
    public void ASagittaOverHalfTheChordOfALaterPrimitive_IsRejected()
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new Stroke([At(0, 0), At(6_000, 0), At(8_000, 0)], [default, new(1_001)]));
    }

    // TD-155: the error of a rejected stroke says which primitive fails, and the check has a name of its own.
    [Fact]
    public void ASagittaOverHalfTheChord_IsRejectedNamingItsPrimitive()
    {
        var error = Assert.Throws<ArgumentException>(
            () => new Stroke([At(0, 0), At(6_000, 0), At(8_000, 0)], [default, new(1_001)]));

        Assert.Equal("primitives", error.ParamName);
        Assert.Contains("primitive 1", error.Message, StringComparison.Ordinal);
        Assert.True(ArcSampling.FitsItsChord(new(0, 0), new(6_000, 0), 3_000));
        Assert.False(ArcSampling.FitsItsChord(new(0, 0), new(6_000, 0), -3_001));
    }

    // CA-GEO003-2, the same position is coincident whatever the anchor or the height
    [Fact]
    public void TwoConsecutivePointsAtTheSamePosition_AreRejected()
    {
        StrokePoint[] points =
        [
            At(0, 0),
            At(6_000, 0),
            new(new Mm2(6_000, 0), new Anchor(AnchorKind.Node, 1), HeightTenthMm: 10),
        ];

        Assert.Throws<ArgumentException>(() => new Stroke(points, new Primitive[2]));
    }

    // CA-GEO003-2, a stroke may close on itself
    [Fact]
    public void AnEarlierPositionRepeatedLater_IsAdmitted()
    {
        var stroke = new Stroke([At(0, 0), At(6_000, 0), At(0, 0)], new Primitive[2]);

        Assert.Equal(3, stroke.Points.Length);
    }

    // CA-GEO003-3
    [Fact]
    public void TheDefaultAnchor_IsNoneWithoutId()
    {
        Assert.Equal(AnchorKind.None, default(Anchor).Kind);
        Assert.Equal(0, default(Anchor).EntityId);
        Assert.Equal(default, new Anchor(AnchorKind.None, 0));
    }

    // CA-GEO003-3
    [Theory]
    [InlineData(AnchorKind.Node, 1L)]
    [InlineData(AnchorKind.Segment, long.MaxValue)]
    public void AnAnchorToAnEntity_KeepsItsKindAndId(AnchorKind kind, long entityId)
    {
        var anchor = new Anchor(kind, entityId);

        Assert.Equal(kind, anchor.Kind);
        Assert.Equal(entityId, anchor.EntityId);
    }

    // CA-GEO003-3
    [Theory]
    [InlineData(AnchorKind.Node, 0L)]
    [InlineData(AnchorKind.Node, -1L)]
    [InlineData(AnchorKind.Segment, 0L)]
    [InlineData(AnchorKind.Segment, long.MinValue)]
    [InlineData(AnchorKind.None, 1L)]
    [InlineData(AnchorKind.None, -1L)]
    [InlineData((AnchorKind)3, 1L)]
    public void AnInconsistentAnchor_IsRejected(AnchorKind kind, long entityId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Anchor(kind, entityId));
    }

    // CA-GEO003-3
    [Fact]
    public void TheDefaultPrimitive_IsALine()
    {
        Assert.Equal(0, default(Primitive).SagittaMm);
    }

    // CA-GEO003-4
    [Fact]
    public void AStroke_DoesNotChangeWithItsSourceArrays()
    {
        StrokePoint[] points = [At(0, 0), At(6_000, 0)];
        Primitive[] primitives = [new(1_000)];
        var stroke = new Stroke(points, primitives);

        points[0] = At(123, 456);
        primitives[0] = new(-2_000);

        Assert.Equal(At(0, 0), stroke.Points[0]);
        Assert.Equal(new Primitive(1_000), stroke.Primitives[0]);
    }

    private static StrokePoint At(int x, int z) => new(new Mm2(x, z));
}
