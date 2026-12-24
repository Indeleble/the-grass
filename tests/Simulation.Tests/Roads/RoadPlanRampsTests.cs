using System;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 061: the ramps of a piece that ends where its section passed before.
public sealed class RoadPlanRampsTests
{
    private const int CutMm = 3_000;
    private const int RampMm = 8_000;

    // C(80;100)→A(120;100)→B(120;120)→E(100;100): E lies on C→A, 20 m from C, and the axis ends there.
    private static readonly Mm2[] EndingOnItself =
        [new(80_000, 100_000), new(120_000, 100_000), new(120_000, 120_000), new(100_000, 100_000)];

    // A fixed grade with a rise, well apart from the plane of the platform everywhere.
    private static readonly Func<long, int> Profile = along => checked(100_000 + (int)along);

    private static readonly PlatformPlane Plane = new(new(100_000, 100_000), 0, 0, 0);

    // CA-H061-1, test (a): the platform at E is laid at the end of the piece, not at its first pass through E.
    [Fact]
    public void Over_APieceEndingWhereItsSectionPassedBefore_LaysThePlatformAtItsEnd()
    {
        var axis = EndingOnItself.AsMemory();
        var lengthMm = AxisWalk.LengthOf(EndingOnItself);
        Assert.Equal(88_284, lengthMm);
        var piece = new RampedPiece(axis, null, new PlatformEnd(CutMm, Plane), JunctionMeasuresTests.Polyline(axis.Span));
        var level = RoadPlanRamps.Over(axis, [piece], RampMm, Profile);

        var onPlatform = lengthMm - (CutMm / 2);
        var onRamp = lengthMm - CutMm - (RampMm / 2);
        var (platformPoint, rampPoint) = (BackFromE(CutMm / 2), BackFromE(CutMm + (RampMm / 2)));
        Assert.True(Math.Abs(Profile(onPlatform) - Plane.HeightAt(platformPoint)) >= 1);
        Assert.True(Math.Abs(Profile(onRamp) - Plane.HeightAt(rampPoint)) >= 1);

        Assert.Equal(Plane.HeightAt(platformPoint), level(platformPoint, onPlatform));
        var ramped = level(rampPoint, onRamp);
        Assert.InRange(ramped, Plane.HeightAt(rampPoint) + 1, Profile(onRamp) - 1);
    }

    // A point of the last chord, B→E, this far back from E.
    private static Mm2 BackFromE(long distanceMm)
    {
        var offset = (int)Math.Round(distanceMm / Math.Sqrt(2));

        return new(100_000 + offset, 100_000 + offset);
    }
}
