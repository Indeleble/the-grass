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

    private static readonly DitchType Earth = new()
    {
        MinWidthCm = 20,
        MaxWidthCm = 100,
        MinDepthUnits = 2_000,
        MaxChosenDepthUnits = 10_000,
        MinIntakeDepthUnits = 500,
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
        var result = DitchBed.Resolve(ChainOf(Lengths(3)), Grounds(0, 0, 0), Earth, default, []);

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

        var result = DitchBed.Resolve(ChainOf(Lengths(2)), Grounds(0, 0), Earth, slope, []);

        Assert.Equal([3_000, 3_000 + drop], result.BedUnits);
    }

    [Fact]
    public void Resolve_EnormousSlope_IsRefusedAsTooDeep()
    {
        var slope = new Ratio(long.MaxValue, 1);

        var result = DitchBed.Resolve(ChainOf(Lengths(3)), Grounds(0, 0, 0), Earth, slope, []);

        Assert.Equal((DitchReasons.TooDeep, 1), (result.Reason, result.FaultFace));
    }

    // It comes without faces: the empty result would read as a ditch that can be dug.
    [Fact]
    public void Resolve_ChainWithAFault_IsNotAccepted()
    {
        var chain = new ChannelChain([], 0, ChannelFault.OutsideMap);

        var error = Record.Exception(() => DitchBed.Resolve(chain, [], Earth, Slope, []));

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
            () => DitchBed.Resolve(ChainOf(Lengths(2)), Grounds(0, 0), Earth, new Ratio(-1, 1_000), []));

    // Only the first face takes a fixed bed yet: better to say so than to ignore the others.
    [Fact]
    public void Resolve_WithAFixedBedBeyondTheFirstFace_IsNotSupportedYet() =>
        Assert.Throws<NotSupportedException>(() => DitchBed.Resolve(
            ChainOf(Lengths(2)), Grounds(0, 0), Earth, Slope, [new PinnedBed(1, new Elevation(-5_000))]));

    // CA-56: the player fixes the bed of the first face, where the water comes in.
    [Theory]
    [InlineData(1_000, 3_000)]
    [InlineData(8_000, 8_000)]
    public void Resolve_IntakeOnTheFirstFace_StartsTheBedThere(int intake, int others)
    {
        var result = DitchBed.Resolve(
            ChainOf(Lengths(3)), Grounds(0, 0, 0), Earth, default, [new PinnedBed(0, new Elevation(-intake))]);

        Assert.Null(result.Reason);
        Assert.Equal([intake, others, others], result.BedUnits);
    }

    [Theory]
    [InlineData(499, DitchReasons.IntakeOutOfRange)]
    [InlineData(500, null)]
    [InlineData(12_000, null)]
    [InlineData(12_001, DitchReasons.IntakeOutOfRange)]
    public void Resolve_IntakeAtTheEndsOfItsRange_IsAcceptedAndBeyondThemIsNot(int intake, string? reason)
    {
        var result = DitchBed.Resolve(
            ChainOf(Lengths(2)), Grounds(0, 0), Earth, default, [new PinnedBed(0, new Elevation(-intake))]);

        Assert.Equal(reason, result.Reason);
        Assert.Equal(reason is null ? null : 0, result.FaultFace);
    }

    // Ground at 10 m and a hollow at 9 m: in a mouth the depth is measured from the ground the ditch runs on, and the
    // row keeps the bed below the lower cell, which there makes it negative (obras hidráulicas 037).
    private const int Land = 100_000;
    private const int Hollow = 90_000;

    [Fact]
    public void Resolve_MouthAtTheStart_MeasuresTheDepthFromTheLand()
    {
        var result = ResolveMouth(Lengths(5), mouth: 0, Deep(3_000), default);

        Assert.Equal([-7_000, 3_000, 3_000, 3_000, 3_000], result.BedUnits);

        // 50 cm x 0.3 m x 10 m: the earth above the hollow is taken out too.
        Assert.Equal(new Volume(1_500_000), result.Excavated);
    }

    // CA-49
    [Theory]
    [InlineData(3_000, 97_000)]
    [InlineData(5_000, 95_000)]
    [InlineData(5_100, 94_900)]
    [InlineData(6_000, 94_000)]
    public void Resolve_MouthAtTheStart_PutsTheBedBelowTheLand(int depth, int bed)
    {
        var result = ResolveMouth(Lengths(3), mouth: 0, Deep(depth), default);

        Assert.Equal(bed, Hollow - result.BedUnits[0]);
    }

    // A ditch deeper than the hollow: its bed is under both cells of the mouth, and the row is positive there too.
    [Fact]
    public void Resolve_MouthOfADitchDeeperThanTheHollow_HasItsBedUnderBothCells()
    {
        var result = ResolveMouth(Lengths(3), mouth: 0, Deep(6_000), default, hollow: 95_000);

        Assert.Equal([1_000, 6_000, 6_000], result.BedUnits);
    }

    // CA-51: with a slope, 19 falls of 6 mm.
    [Theory]
    [InlineData(0, 97_000)]
    [InlineData(3, 95_860)]
    public void Resolve_MouthAtTheEnd_KeepsTheBedOfTheDitch(int permille, int bed)
    {
        var result = ResolveMouth(Lengths(20), mouth: 19, Deep(3_000), new Ratio(permille, 1_000));

        Assert.Equal(bed, Hollow - result.BedUnits[19]);
    }

    // CA-54: the limit of 1.5 m is measured from the land, not from the hollow.
    [Theory]
    [InlineData(84, null)]
    [InlineData(85, 84)]
    public void Resolve_MouthWithASlope_HasItsLimitFromTheLand(int faces, int? fault)
    {
        var result = ResolveMouth(Lengths(faces), mouth: 0, Deep(10_000), Slope);

        Assert.Equal(fault, result.FaultFace);
    }

    [Fact]
    public void Resolve_MouthOnFlatGround_HasNoLimitOfLength()
    {
        var result = ResolveMouth(Lengths(1_000), mouth: 0, Deep(10_000), default);

        Assert.Null(result.Reason);
        Assert.Equal(1_000, result.BedUnits.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Resolve_NotOneReferencePerFace_IsNotAccepted(int references)
    {
        var error = Record.Exception(() => DitchBed.Resolve(
            ChainOf(Lengths(2)), Grounds(0, 0), Grounds(new int[references]), Earth, Slope, []));

        Assert.Equal("rowReferences", Assert.IsType<ArgumentException>(error).ParamName);
    }

    private static DitchType Deep(int depthUnits) => Earth with { DepthUnits = depthUnits, MaxDepthUnits = 15_000 };

    private static DitchBedResult ResolveMouth(
        IReadOnlyList<int> lengthsMm, int mouth, DitchType type, Ratio slope, int hollow = Hollow)
    {
        var grounds = Grounds([.. Enumerable.Repeat(Land, lengthsMm.Count)]);
        var references = (Elevation[])grounds.Clone();
        references[mouth] = new Elevation(hollow);

        return DitchBed.Resolve(ChainOf(lengthsMm), grounds, references, type, slope, []);
    }

    private static DitchBedResult Resolve(IReadOnlyList<int> lengthsMm, IReadOnlyList<Elevation> grounds) =>
        DitchBed.Resolve(ChainOf(lengthsMm), grounds, Earth, Slope, []);

    private static int[] Lengths(int faces) => [.. Enumerable.Repeat(FaceMm, faces)];

    private static Elevation[] Grounds(params int[] units) => [.. units.Select(value => new Elevation(value))];

    private static ChannelChain ChainOf(IReadOnlyList<int> lengthsMm) => new(
        [.. lengthsMm.Select((length, face) => new ResolvedFace(new FaceIndex(face), (ushort)length))],
        lengthsMm.Sum());
}
