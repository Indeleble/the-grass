using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.HydraulicWorks;

/// <summary>F1: the bed of a ditch and the earth it takes out (CA-03, CA-04, CA-05 and CA-39).</summary>
public sealed class DitchBedTests
{
    private const int FaceMm = 2_000;

    private static readonly Ratio Slope = new(3, 1_000);

    private static readonly DitchType Narrow = new()
    {
        WidthCm = 50,
        DepthUnits = 3_000,
        MaxDepthUnits = 12_000,
        DefaultSlope = new Ratio(3, 1_000),
        MinCurveRadiusMm = 2_000,
    };

    [Theory]
    [InlineData(100, 40, 40)]
    [InlineData(40, 100, 40)]
    [InlineData(-5, -5, -5)]
    public void GroundOf_TwoCells_IsTheLowerOne(int first, int second, int expected) =>
        Assert.Equal(new Elevation(expected), DitchBed.GroundOf(new Elevation(first), new Elevation(second)));

    // CA-03
    [Fact]
    public void Resolve_FlatGround_LowersTheBedSixtyUnitsAFace()
    {
        var result = Resolve(Lengths(10), Grounds(new int[10]));

        Assert.Equal(Enumerable.Range(0, 10).Select(face => 3_000 + (60 * face)), result.BedUnits);
        Assert.Null(result.Reason);
        Assert.Null(result.FaultFace);

        // 0.5 m wide, faces of 2 m, depths that add up to 3.27 m.
        Assert.Equal(new Volume(3_270_000), result.Excavated);
    }

    // CA-04
    [Fact]
    public void Resolve_RisingGround_NeverRaisesTheBed()
    {
        int[] grounds = [0, 1_250, 2_500, 3_750, 5_000];

        var result = Resolve(Lengths(grounds.Length), Grounds(grounds));

        var beds = result.BedUnits.Select((below, face) => grounds[face] - below).ToArray();
        Assert.Equal([-3_000, -3_060, -3_120, -3_180, -3_240], beds);
        Assert.Equal([3_000, 4_310, 5_620, 6_930, 8_240], result.BedUnits);
        Assert.Equal(new Volume(2_810_000), result.Excavated);
    }

    [Fact]
    public void Resolve_FallingGround_FollowsItAtTheDepthOfTheType()
    {
        var result = Resolve(Lengths(3), Grounds(0, -1_000, -2_000));

        Assert.Equal([3_000, 3_000, 3_000], result.BedUnits);
    }

    // After a hollow the bed stays low: it does not come back up with the ground.
    [Fact]
    public void Resolve_GroundBackUpAfterAHollow_KeepsTheBedDown()
    {
        var result = Resolve(Lengths(3), Grounds(0, -2_000, 0));

        Assert.Equal([3_000, 3_000, 5_060], result.BedUnits);
    }

    // CA-05
    [Fact]
    public void Resolve_CutAtTheMaximumDepth_IsAccepted()
    {
        var result = Resolve(Lengths(2), Grounds(0, 8_940));

        Assert.Null(result.Reason);
        Assert.Equal(12_000, result.BedUnits[1]);
    }

    [Fact]
    public void Resolve_CutOneUnitTooDeep_IsRefusedNamingTheFirstFace()
    {
        var result = Resolve(Lengths(4), Grounds(0, 0, 9_001, 20_000));

        // Face 2 would be cut 9 001 + 3 000 + 120 units deep.
        Assert.Equal(DitchReasons.TooDeep, result.Reason);
        Assert.Equal(2, result.FaultFace);
        Assert.Empty(result.BedUnits);
        Assert.Equal(default, result.Excavated);
    }

    // CA-39: a straight line at 45 degrees shares 1 414 or 1 415 mm to each face.
    [Fact]
    public void Resolve_FacesOfUnevenLength_UsesTheLengthOfEachOne()
    {
        int[] lengths = [1_414, 1_414, 1_414, 1_415];

        var result = Resolve(lengths, Grounds(new int[4]));

        Assert.Equal([3_000, 3_042, 3_084, 3_126], result.BedUnits);

        // 50 cm x (3000x1414 + 3042x1414 + 3084x1414 + 3126x1415) / 1000.
        Assert.Equal(new Volume(866_373), result.Excavated);
    }

    // The drop of a face is rounded to the nearest unit, halves up.
    [Theory]
    [InlineData(1_450, 44)]
    [InlineData(1_416, 42)]
    [InlineData(1_484, 45)]
    public void Resolve_DropOfAFace_IsRoundedOnce(int lengthMm, int drop)
    {
        var result = Resolve([FaceMm, lengthMm], Grounds(0, 0));

        Assert.Equal(3_000 + drop, result.BedUnits[1]);
    }

    [Fact]
    public void Resolve_NoSlopeOnFlatGround_KeepsTheBedLevel()
    {
        var result = DitchBed.Resolve(ChainOf(Lengths(3)), Grounds(0, 0, 0), Narrow, default, []);

        Assert.Equal([3_000, 3_000, 3_000], result.BedUnits);
    }

    // A mod may write 1/300 with all the digits of a double: the drop of a face of 2 m is 66.67 units.
    [Theory]
    [InlineData(6_666_666_666_666_667, 2_000_000_000_000_000_000, 67)]
    [InlineData(333_333_333_333_333, 100_000_000_000_000_000, 67)]
    [InlineData(1, long.MaxValue, 0)]
    public void Resolve_SlopeOfManyDigits_IsStillExact(long numerator, long denominator, int drop)
    {
        var slope = new Ratio(numerator, denominator);

        var result = DitchBed.Resolve(ChainOf(Lengths(2)), Grounds(0, 0), Narrow, slope, []);

        Assert.Equal([3_000, 3_000 + drop], result.BedUnits);
    }

    [Fact]
    public void Resolve_EnormousSlope_IsRefusedAsTooDeep()
    {
        var slope = new Ratio(long.MaxValue, 1);

        var result = DitchBed.Resolve(ChainOf(Lengths(3)), Grounds(0, 0, 0), Narrow, slope, []);

        Assert.Equal((DitchReasons.TooDeep, 1), (result.Reason, result.FaultFace));
    }

    // It comes without faces: the empty result would read as a ditch that can be dug.
    [Fact]
    public void Resolve_ChainWithAFault_IsNotAccepted()
    {
        var chain = new ChannelChain([], 0, ChannelFault.OutsideMap);

        var error = Record.Exception(() => DitchBed.Resolve(chain, [], Narrow, Slope, []));

        Assert.Equal("chain", Assert.IsType<ArgumentException>(error).ParamName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Resolve_NotOneGroundPerFace_IsNotAccepted(int grounds)
    {
        var error = Record.Exception(() => Resolve(Lengths(2), Grounds(new int[grounds])));

        Assert.Equal("faceGrounds", Assert.IsType<ArgumentException>(error).ParamName);
    }

    [Fact]
    public void Resolve_SlopeThatClimbs_IsNotAccepted() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => DitchBed.Resolve(ChainOf(Lengths(2)), Grounds(0, 0), Narrow, new Ratio(-1, 1_000), []));

    // Fixed beds come after the MVP: better to say so than to ignore them.
    [Fact]
    public void Resolve_WithAPinnedBed_IsNotSupportedYet() =>
        Assert.Throws<NotSupportedException>(() => DitchBed.Resolve(
            ChainOf(Lengths(2)), Grounds(0, 0), Narrow, Slope, [new PinnedBed(1, new Elevation(-5_000))]));

    private static DitchBedResult Resolve(IReadOnlyList<int> lengthsMm, IReadOnlyList<Elevation> grounds) =>
        DitchBed.Resolve(ChainOf(lengthsMm), grounds, Narrow, Slope, []);

    private static int[] Lengths(int faces) => [.. Enumerable.Repeat(FaceMm, faces)];

    private static Elevation[] Grounds(params int[] units) => [.. units.Select(value => new Elevation(value))];

    private static ChannelChain ChainOf(IReadOnlyList<int> lengthsMm) => new(
        [.. lengthsMm.Select((length, face) => new ResolvedFace(new FaceIndex(face), (ushort)length))],
        lengthsMm.Sum());
}
