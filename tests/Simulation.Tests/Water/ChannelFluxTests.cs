using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The formula of a single face with channel (obras hidráulicas 009; ADR-0020 D1), against the sums done by hand:
/// the GPU copies it in 012.
/// </summary>
public sealed class ChannelFluxTests
{
    // One second in ten substeps.
    private const int Substeps = 10;
    private const double SubstepSeconds = 0.1;
    private const double UnitsPerCubicMetre = 10_000;
    private const double CellSide = 2;
    private const double Gravity = 9.81;

    // The two cells at 10 m, the channel 0.3 m below: 5 cm of water over the ground on one side, 2.5 cm on the other.
    private const long Bed = 10 * ChannelTestSolver.UnitsPerMetre;
    private const int High = 2_000;
    private const int Low = 1_000;
    private const double SheetDepth = 0.05;
    private const double ChannelDepth = 0.35;
    private const double Drop = 0.025;
    private const int Plenty = 1_000_000;

    // What a face may take from a cell with 4,000 units.
    private const int Scarce = 4_000;
    private const int Quarter = 1_000;

    // Far more than it takes the flow to stop changing.
    private const int SubstepsToSettle = 20_000;

    private static readonly ChannelFace Ditch = new(50, 3_000, 200, 1_000, false);

    [Theory]
    [InlineData(141)]
    [InlineData(200)]
    [InlineData(283)]
    public void TheSlopeOfTheChannel_IsOverTheLengthOfItsFace(int lengthCm)
    {
        var move = Move(Ditch with { LengthCm = (ushort)lengthCm });

        // From rest there is no friction: g · h · Δt · slope.
        Assert.Equal(Gravity * ChannelDepth * SubstepSeconds * Drop / (lengthCm / 100.0), move.Channel.Flow, 1e-9);
        Assert.Equal(Gravity * SheetDepth * SubstepSeconds * Drop / CellSide, move.Sheet.Flow, 1e-9);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    public void TheSheet_TakesTheSideThatTheChannelLeaves(int widthCm)
    {
        var move = Move(Ditch with { WidthCm = (ushort)widthCm });

        var width = widthCm / 100.0;
        Assert.Equal(move.Channel.Flow * width * SubstepSeconds * UnitsPerCubicMetre, Moved(move.Channel), 1e-6);
        Assert.Equal(
            move.Sheet.Flow * (CellSide - width) * SubstepSeconds * UnitsPerCubicMetre, Moved(move.Sheet), 1e-6);
    }

    // In both directions: the donor is the cell that the water leaves.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void TheFlowsOfBoth_TakeTogetherAQuarterOfTheDonor(int direction)
    {
        var move = MoveFast(direction, remainder: 0);

        var units = ((move.Sheet.Flow * (CellSide - 0.5)) + (move.Channel.Flow * 0.5))
            * SubstepSeconds * UnitsPerCubicMetre;
        Assert.Equal(direction * Quarter, units, 1e-6);
    }

    // A cell with its water in the ditch gives each of its channels an equal share (obras hidráulicas 054).
    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 2)]
    [InlineData(-1, 2)]
    [InlineData(1, 3)]
    [InlineData(-1, 3)]
    public void AFaceWithChannel_TakesItsShareOfTheDonor(int direction, int shares)
    {
        var move = MoveFast(direction, direction * (WaterKernelCoefficients.RemainderScale - 1), shares);

        Assert.Equal(direction * (Scarce / shares), move.Sheet.Units + move.Channel.Units);
    }

    // Each remainder is almost a unit: with those of the flows, they add one more than the quarter.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void TheRemaindersOfBoth_DoNotTakeMoreThanTheQuarter(int direction)
    {
        var move = MoveFast(direction, direction * (WaterKernelCoefficients.RemainderScale - 1));

        Assert.Equal(direction * Quarter, move.Sheet.Units + move.Channel.Units);
        Assert.Equal(0, move.Channel.Remainder);
    }

    // The steady flow of a ditch brim full on a slope of 0.003 is that of Manning with the radius of its section,
    // floor and both walls (ADR-0020, note of 2026-12-29): in L/s, with n = 0.035.
    [Theory]
    [InlineData(20, 2_000, 10.3)]
    [InlineData(50, 3_000, 62.2)]
    [InlineData(100, 3_000, 154)]
    [InlineData(100, 10_000, 752)]
    [InlineData(20, 10_000, 63.3)]
    public void TheSteadyFlowOfAChannel_IsSlowedByItsWallsToo(int widthCm, int depth, double litresPerSecond) =>
        AssertSteadyFlow(widthCm, depth, sheetUnits: 0, litresPerSecond);

    // The walls end at the ground: above it there is only more water at the sides (036, review r1155). The sums are
    // those of Manning with the depth over the bed and the perimeter width + 2 × depth of the ditch; a bed above the
    // ground has no walls.
    [Theory]
    [InlineData(50, 3_000, 716)]
    [InlineData(20, 2_000, 204)]
    [InlineData(20, 10_000, 201)]
    [InlineData(50, -1_000, 656)]
    public void TheWallsOfAFloodedChannel_EndAtTheGround(int widthCm, int depth, double litresPerSecond) =>
        AssertSteadyFlow(widthCm, depth, sheetUnits: ChannelTestSolver.UnitsPerMetre, litresPerSecond);

    // A free fall (obras hidráulicas 037): the water of a cell below the bed of the channel does not count below it.
    // 10 cm over the bed and the other side 0.5 m under it: close to the critical flow, 0.10 m²/s, both ways.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void AFall_DoesNotPullWithTheWholeDrop(int direction)
    {
        var flow = SteadyFallFlow(direction, waterUnderTheBed: 0.5);

        Assert.InRange(direction * flow, 0.09, 0.15);
    }

    [Fact]
    public void BelowTheBed_TheLevelOfTheOtherSideDoesNotCount() => Assert.Equal(
        SteadyFallFlow(1, waterUnderTheBed: 0.1), SteadyFallFlow(1, waterUnderTheBed: 0.3));

    // A step of a sloping ditch: the surface of the far cell is under the bed of this face, but its bed is not above
    // that cell, so its level still counts whole.
    [Fact]
    public void ALevelUnderABedThatIsNotAboveItsCell_CountsWhole()
    {
        var from = new FaceSide(Bed - 8_000, Bed, Plenty);
        var to = new FaceSide(Bed - 16_000, Bed, Plenty);

        var move = ChannelFlux.Move(Flux(), from, to, Ditch, default, default);

        // 0.1 m over the bed, 0.3 m below the ground, and 0.2 m of fall over 2 m.
        Assert.Equal(Gravity * 0.1 * SubstepSeconds * 0.1, move.Channel.Flow, 1e-9);
    }

    // The bed of the channel 1 m above the lower cell; metres of the far water under that bed.
    private static double SteadyFallFlow(int direction, double waterUnderTheBed)
    {
        const long metre = ChannelTestSolver.UnitsPerMetre;
        const long sill = Bed - metre;
        var channel = new ChannelFace(50, -10_000, 200, 1_000, false);
        var land = new FaceSide(sill + (metre / 10), sill + (3 * metre / 10), Plenty);
        var hollow = new FaceSide(sill - (long)(waterUnderTheBed * metre), sill - metre, Plenty);
        var (from, to) = direction > 0 ? (land, hollow) : (hollow, land);
        var flux = Flux();
        var move = default(ChannelledMove);
        for (var substep = 0; substep < SubstepsToSettle; substep++)
        {
            move = ChannelFlux.Move(flux, from, to, channel, default, new FaceMemory(move.Channel.Flow, 0, 0));
        }

        return move.Channel.Flow;
    }

    private static void AssertSteadyFlow(int widthCm, int depth, int sheetUnits, double litresPerSecond)
    {
        const int lengthCm = 200;

        // A fall of 0.003 over the 2 m of the face, in water units. Without sheet the water is flush with the ground
        // on the higher side, and the depth over the bed is that of the ditch.
        const long fall = 240;
        var channel = new ChannelFace((ushort)widthCm, depth, lengthCm, 1_000, false);
        var from = new FaceSide(Bed + sheetUnits, Bed, Plenty);
        var to = new FaceSide(Bed + sheetUnits - fall, Bed, Plenty);
        var flux = Flux();
        var move = default(ChannelledMove);
        for (var substep = 0; substep < SubstepsToSettle; substep++)
        {
            move = ChannelFlux.Move(flux, from, to, channel, default, new FaceMemory(move.Channel.Flow, 0, 0));
        }

        var litres = move.Channel.Flow * (widthCm / 100.0) * 1_000;
        Assert.InRange(litres, 0.98 * litresPerSecond, 1.02 * litresPerSecond);
    }

    private static ChannelledMove Move(in ChannelFace channel) => ChannelFlux.Move(
        Flux(), new FaceSide(Bed + High, Bed, Plenty), new FaceSide(Bed + Low, Bed, Plenty), channel, default, default);

    // Old flows far above what the donor, short of water, can give.
    private static ChannelledMove MoveFast(int direction, int remainder, int shares = 4)
    {
        var (from, to) = direction > 0 ? (Scarce, Plenty) : (Plenty, Scarce);
        const double fast = 30;

        return ChannelFlux.Move(
            Flux(),
            new FaceSide(Bed + High, Bed, from, from / shares),
            new FaceSide(Bed + High, Bed, to, to / shares),
            Ditch,
            new FaceMemory(direction * fast, direction * fast, remainder),
            new FaceMemory(direction * fast, 0, remainder));
    }

    private static double Moved(FaceMove move) =>
        move.Units + (move.Remainder / (double)WaterKernelCoefficients.RemainderScale);

    private static SurfaceFlux Flux() =>
        new(WaterTestValley.Parameters with { StepSeconds = 1 }, Substeps, new DepthCubeRoots());
}
