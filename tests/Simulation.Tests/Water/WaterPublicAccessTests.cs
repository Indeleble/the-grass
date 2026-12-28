using System;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The public surface a GPU solver reads and loads the water through, without deriving anything of its own
/// (hidrología 042, D39).
/// </summary>
public sealed class WaterPublicAccessTests
{
    private const int Side = 16;
    private const uint PositiveInfinityBits = 0x7F80_0000;
    private const uint QuietNaNBits = 0x7FC0_0000;
    private static readonly GridShape Shape = new(32, 16, 16);

    // --- CA-HID042-1: the state in bulk ---

    [Fact]
    public void CopiedState_LoadedIntoAnotherAndCopiedAgain_KeepsEveryBit()
    {
        using var valley = DamBreak();
        valley.Run(20);
        var first = Buffers(valley.State);

        var other = new WaterState(valley.State.Shape);
        other.LoadFrom(first.Water, first.FlowBits, first.Remainders);
        var second = Buffers(other);

        Assert.Equal(first.Water, second.Water);
        Assert.Equal(first.FlowBits, second.FlowBits);
        Assert.Equal(first.Remainders, second.Remainders);
        Assert.Contains(first.FlowBits, bits => bits != 0);
        Assert.Contains(first.Remainders, left => left != 0);
    }

    [Fact]
    public void CopiedFlows_AreTheBitsOfTheStoredFlow()
    {
        var state = new WaterState(Shape);
        state.SetFlow(new FaceIndex(3), -0.375);
        state.SetRemainder(new FaceIndex(5), -7);
        state.SetWater(new CellIndex(2), 9);

        var copy = Buffers(state);

        Assert.Equal(BitConverter.SingleToUInt32Bits(-0.375f), copy.FlowBits[3]);
        Assert.Equal(-7, copy.Remainders[5]);
        Assert.Equal(9, copy.Water[2]);
    }

    [Theory]
    [InlineData(PositiveInfinityBits)]
    [InlineData(PositiveInfinityBits | 0x8000_0000)]
    [InlineData(QuietNaNBits)]
    public void LoadingAFlowThatIsNotFinite_IsRejectedAndChangesNothing(uint bits)
    {
        var state = new WaterState(Shape);
        var flows = new uint[Shape.FaceCount];
        flows[^1] = bits;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => state.LoadFrom(Ones(Shape.CellCount), flows, new int[Shape.FaceCount]));
        Assert.Equal(0, state.WaterAt(new CellIndex(0)));
    }

    [Fact]
    public void LoadingNegativeWater_IsRejected()
    {
        var state = new WaterState(Shape);
        var water = new int[Shape.CellCount];
        water[^1] = -1;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => state.LoadFrom(water, new uint[Shape.FaceCount], new int[Shape.FaceCount]));
    }

    // CA-H050-1: a remainder is a fraction of a unit, below 2³⁰ in absolute value; FaceCarry overflows otherwise.
    [Theory]
    [InlineData(WaterKernelCoefficients.RemainderScale)]
    [InlineData(-WaterKernelCoefficients.RemainderScale)]
    [InlineData(int.MinValue)]
    public void LoadingARemainderOfAWholeUnitOrMore_IsRejected(int remainder)
    {
        var state = new WaterState(Shape);
        var remainders = new int[Shape.FaceCount];
        remainders[^1] = remainder;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => state.LoadFrom(Ones(Shape.CellCount), new uint[Shape.FaceCount], remainders));
        Assert.Equal(0, state.WaterAt(new CellIndex(0)));
    }

    [Theory]
    [InlineData(WaterKernelCoefficients.RemainderScale - 1)]
    [InlineData(-(WaterKernelCoefficients.RemainderScale - 1))]
    public void LoadingTheLargestRemainderBelowAWholeUnit_IsAccepted(int remainder)
    {
        var state = new WaterState(Shape);
        var remainders = new int[Shape.FaceCount];
        remainders[^1] = remainder;
        state.LoadFrom(Ones(Shape.CellCount), new uint[Shape.FaceCount], remainders);

        var copied = new int[Shape.FaceCount];
        state.CopyTo(new int[Shape.CellCount], new uint[Shape.FaceCount], copied);

        Assert.Equal(remainder, copied[^1]);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(0, 0, -1)]
    public void BuffersOfAnotherLength_AreRejected(int waterDelta, int flowDelta, int remainderDelta)
    {
        var state = new WaterState(Shape);
        var water = new int[Shape.CellCount + waterDelta];
        var flows = new uint[Shape.FaceCount + flowDelta];
        var remainders = new int[Shape.FaceCount + remainderDelta];

        Assert.Throws<ArgumentException>(() => state.LoadFrom(water, flows, remainders));
        Assert.Throws<ArgumentException>(() => state.CopyTo(water, flows, remainders));
    }

    // --- CA-HID042-2: the coefficients of the kernel ---

    [Fact]
    public void Coefficients_AreThoseOfTheParametersAndTheSubsteps()
    {
        var coefficients = new WaterKernelCoefficients(WaterTestValley.Parameters, 4);

        Assert.Equal(15.0, coefficients.SubstepSeconds);
        Assert.Equal(0.9, coefficients.Theta);
        Assert.Equal(0.0001, coefficients.MinFlowDepthMetres);
        Assert.Equal(9.81 * 15.0 * 0.035 * 0.035, coefficients.FrictionFactor);
        Assert.Equal(4, coefficients.FilmUnits);
        Assert.Equal(9.81, WaterKernelCoefficients.Gravity);
        Assert.Equal(2.0, WaterKernelCoefficients.CellSideMetres);
        Assert.Equal(10_000.0, WaterKernelCoefficients.UnitsPerCubicMetre);
        Assert.Equal(1 / 40_000.0, WaterKernelCoefficients.UnitDepthMetres);
        Assert.Equal(4, WaterKernelCoefficients.DonorShare);
        Assert.Equal(1 << 30, WaterKernelCoefficients.RemainderScale);
        Assert.Equal(8.0, WaterKernelCoefficients.CubeRootLimit);
        Assert.Equal(4L, WaterKernelCoefficients.UnitsPerElevationUnit);
    }

    [Fact]
    public void FilmUnits_FollowTheMinimumSheetToTheLastUnit()
    {
        var parameters = WaterTestValley.Parameters with { MinFlowDepthMetres = new ModApi.Numerics.Ratio(1, 1_000) };

        var coefficients = new WaterKernelCoefficients(parameters, 2);

        Assert.Equal(40, coefficients.FilmUnits);
    }

    // --- CA-HID042-3: the same result ---

    // Taken from the twin before the coefficients moved; it changes only if the arithmetic of the core does,
    // as it did in story hidrologia 059 (the θ diffusion, which evens out what the cells gain).
    [Fact]
    public void DamBreak_AfterSixtySteps_HasTheFingerprintOfBeforeTheCoefficientsMoved()
    {
        using var valley = DamBreak();
        valley.Run(60);

        Assert.Equal(8_093_291_722_618_942_993UL, Fingerprint(valley.State));
    }

    // --- CA-HID042-4: the summarizer ---

    [Fact]
    public void SummaryOfTheExportedState_IsTheSummaryOfTheStep()
    {
        using var valley = DamBreak();
        valley.Run(5);
        var bed = WaterTestValley.Bed(valley.State.Shape, BedMetres)
            .Select(level => level.Units * WaterKernelCoefficients.UnitsPerElevationUnit)
            .ToArray();

        var chunks = WaterChunkSummarizer.Summarize(valley.State, bed);

        var summary = valley.LastSummary;
        Assert.Equal(summary.ChunkCount, chunks.Length);
        for (var i = 0; i < chunks.Length; i++)
        {
            Assert.Equal(summary.At(new TerrainChunk(i)), chunks[i]);
        }

        Assert.Contains(chunks, chunk => chunk.WetCells > 0);
    }

    // --- CA-HID042-5: the requests of a step ---

    [Fact]
    public void Requests_AreGroupedByCellInCanonicalOrder()
    {
        var input = new WaterStepInput
        {
            Withdrawals = [new(new CellIndex(2), 1, 5, 10), new(new CellIndex(7), 0, 1, 3)],
            Transfers =
            [
                new(new CellIndex(2), new CellIndex(9), 0, 9, 4),
                new(new CellIndex(2), new CellIndex(4), 1, 7, 6),
                new(new CellIndex(5), new CellIndex(9), 0, 1, 2),
            ],
        };

        var groups = WaterSources.RequestsByCell(input);

        Assert.Equal([2, 5, 7], groups.Select(group => group.Cell.Value));
        Assert.Equal(
            [new WaterRequest(0, true, 4), new WaterRequest(0, false, 10), new WaterRequest(1, true, 6)],
            groups[0].Requests);
        Assert.Equal([new WaterRequest(2, true, 2)], groups[1].Requests);
        Assert.Equal([new WaterRequest(1, false, 3)], groups[2].Requests);
    }

    [Fact]
    public void Arrivals_AreGroupedByDestinationInTheOrderOfApply()
    {
        var input = new WaterStepInput
        {
            Transfers =
            [
                new(new CellIndex(2), new CellIndex(9), 0, 9, 4),
                new(new CellIndex(5), new CellIndex(4), 0, 1, 2),
            ],
            Deposits = [new(new CellIndex(4), 7), new(new CellIndex(9), 1)],
            RiverInflows = [new(new CellIndex(1), 5), new(new CellIndex(9), 8)],
        };

        var groups = WaterSources.ArrivalsByCell(input);

        Assert.Equal([1, 4, 9], groups.Select(group => group.Cell.Value));
        Assert.Equal([new WaterArrival(WaterArrivalKind.RiverInflow, 0)], groups[0].Arrivals);
        Assert.Equal(
            [new WaterArrival(WaterArrivalKind.Transfer, 1), new WaterArrival(WaterArrivalKind.Deposit, 0)],
            groups[1].Arrivals);
        Assert.Equal(
            [
                new WaterArrival(WaterArrivalKind.Transfer, 0),
                new WaterArrival(WaterArrivalKind.Deposit, 1),
                new WaterArrival(WaterArrivalKind.RiverInflow, 1),
            ],
            groups[2].Arrivals);
    }

    private static double BedMetres(int x, int z) => (0.5 * (Side - z)) + (z < Side / 2 ? 3 : 0);

    private static WaterTestValley DamBreak() =>
        new(Side, Side, BedMetres, (_, z) => z < 2 ? 2 : 0);

    private static (int[] Water, uint[] FlowBits, int[] Remainders) Buffers(WaterState state)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        return (water, flows, remainders);
    }

    private static int[] Ones(int length) => Enumerable.Repeat(1, length).ToArray();

    // FNV-1a over the water, the flows and the remainders, read through the per-cell accessors.
    private static ulong Fingerprint(WaterState state)
    {
        var hash = 14_695_981_039_346_656_037UL;
        void Mix(long value)
        {
            hash ^= (ulong)value;
            hash *= 1_099_511_628_211UL;
        }

        for (var i = 0; i < state.Shape.CellCount; i++)
        {
            Mix(state.WaterAt(new CellIndex(i)));
        }

        for (var i = 0; i < state.Shape.FaceCount; i++)
        {
            Mix(BitConverter.DoubleToInt64Bits(state.FlowAt(new FaceIndex(i))));
            Mix(state.RemainderAt(new FaceIndex(i)));
        }

        return hash;
    }
}
