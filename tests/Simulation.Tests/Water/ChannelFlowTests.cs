using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Water that enters and runs along a channel (obras hidráulicas 009; ADR-0020 D1, D3 and D9).</summary>
public sealed class ChannelFlowTests
{
    private const int Metre = ChannelTestSolver.UnitsPerMetre;

    // A pit of 20 × 20 cells with 1 m of water, in flat ground 0.1 m above it, so that a wave does not spill over
    // the rim; a straight chain of channel leaves it towards the east. The face out of the pit is 0.3 m under the
    // bed of the pit; the others, 0.3 m under the surface of the pit.
    private const int PitSide = 20;
    private const int Row = 10;
    private const int ChainFaces = 10;
    private const int LastCell = PitSide - 1 + ChainFaces;
    private const double Ground = 10.1;
    private const double PitBed = 9;
    private const double Sill = 9.7;
    private const double OutOfThePit = 8.7;
    // Steps of 60 s: within the Courant number the planner keeps for 1 m of water.
    private const int Substeps = 200;

    // For the runs of 1,000 steps (CA-23): steps of 2 s, short enough for 8 substeps.
    private const int ShortSteps = 1_000;
    private const int ShortSubsteps = 8;
    private static readonly GridShape Shape = new(32, 32, 16);

    [Fact]
    [Trait("Category", "Slow")]
    public void AChainBelowTheSurfaceOfAPit_FillsItsLastCell()
    {
        using var canal = Pit(depth: 1);

        canal.Step(Substeps, ChannelTestSolver.Edits(Chain(canal, Sill)));
        canal.Run(599, Substeps);

        Assert.True(canal.DitchDepth(LastCell, Row) >= 0.010, $"{canal.DitchDepth(LastCell, Row)} m");
        AssertBalance(canal);
    }

    // CA-10, limit case 1: the sill stays above the surface of the pit, so the water stops before it.
    [Fact]
    public void AChainWithASillAboveTheSurfaceOfThePit_GetsNothingBeyondIt()
    {
        using var canal = Pit(depth: 0.1);

        canal.Step(Substeps, ChannelTestSolver.Edits(Chain(canal, Sill)));
        canal.Run(99, Substeps);

        Assert.True(canal.WaterAt(PitSide, Row) > 0);
        Assert.All(Enumerable.Range(PitSide + 1, ChainFaces - 1), x => Assert.Equal(0, canal.WaterAt(x, Row)));
        AssertBalance(canal);
    }

    [Fact]
    public void AShutFace_LetsNothingThrough()
    {
        using var canal = Pit(depth: 1);
        var shut = Chain(canal, Sill).Select((edit, i) =>
            i == 0 ? new ChannelEdit(edit.Face, edit.Channel!.Value with { OpeningPermille = 0 }) : edit);

        canal.Step(Substeps, ChannelTestSolver.Edits(shut));
        canal.Run(99, Substeps);

        Assert.Equal(0, canal.WaterAt(PitSide + 1, Row));
    }

    // CA-17, limit case 4.
    [Fact]
    public void AChainFromAnEmptyPit_GetsNothing()
    {
        using var canal = Pit(depth: 0);

        canal.Step(Substeps, ChannelTestSolver.Edits(Chain(canal, Sill)));
        canal.Run(99, Substeps);

        Assert.Equal(0, canal.Total);
    }

    [Fact]
    public void RemovingARowWithWaterInIt_KeepsTheWaterInTheCell_AndForgetsItsFlow()
    {
        using var canal = Pit(depth: 1);
        canal.Step(Substeps, ChannelTestSolver.Edits(Chain(canal, Sill)));
        canal.Run(9, Substeps);
        var removed = canal.East(PitSide + 2, Row);
        Assert.NotEqual(0, canal.State.ChannelFlowAt(removed));

        canal.Step(Substeps, ChannelTestSolver.Edits([ChannelEdit.Removal(removed)]));
        canal.Run(20, Substeps);

        var state = canal.State;
        Assert.Equal(0, state.ChannelFlowAt(removed));
        Assert.Equal(0, state.ChannelRemainderAt(removed));
        Assert.Equal(ChainFaces - 1, state.ChannelCount);
        AssertBalance(canal);
        Assert.All(Enumerable.Range(0, Shape.CellCount), i => Assert.True(state.WaterAt(new CellIndex(i)) >= 0));
    }

    // The film is measured on η − floor of the ditch: a dry cell below does not move 1 mm of water while the film
    // is thicker than it.
    [Theory]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    public void AThinSheetOnTheFloorOfADitch_MovesOnlyAboveTheFilm(int unitsFromTheFilm, bool moves)
    {
        // A film of 2 mm: 80 units of depth. A ditch of 1 m² holds it in a quarter of the units of its cell.
        const int filmDepth = 80;
        var parameters = WaterTestValley.Parameters with { MinFlowDepthMetres = new(2, 1_000) };
        var shape = new GridShape(8, 8, 4);
        const int water = (filmDepth / 4);
        using var canal = new ChannelTestSolver(
            shape,
            (_, _) => Ground,
            (x, z) => x == 2 && z == 2 ? (water + unitsFromTheFilm) / (double)Metre : 0,
            parameters);

        canal.Step(8, ChannelTestSolver.Edits([canal.Channel(canal.East(2, 2), Sill)]));
        canal.Run(20, 8);

        Assert.Equal(moves, canal.WaterAt(3, 2) > 0);
        AssertBalance(canal);
    }

    [Fact]
    public void WithOneAndSixteenThreads_TheStateIsTheSame()
    {
        var one = RunPit(WaterTestValley.Runner, chunks: 0);
        var sixteen = RunPit(new PartitionRunner(16), chunks: 0);

        AssertSame(one, sixteen);
    }

    // CA-23.
    [Fact]
    public void AStepRunInPieces_LeavesTheSameState()
    {
        var whole = RunPit(WaterTestValley.Runner, chunks: 0);
        var pieces = RunPit(WaterTestValley.Runner, chunks: 3);

        AssertSame(whole, pieces);
    }

    [Fact]
    public void ComputingOnlyTheActiveChunks_LeavesTheStateOfComputingThemAll()
    {
        var active = RunPit(WaterTestValley.Runner, chunks: 0);
        var every = RunPit(WaterTestValley.Runner, chunks: 0, computeEveryChunk: true);

        AssertSame(every, active);
    }

    private static WaterState RunPit(IPartitionRunner runner, int chunks, bool computeEveryChunk = false)
    {
        var parameters = WaterTestValley.Parameters with { StepSeconds = 2 };
        using var canal = Pit(depth: 1, runner, computeEveryChunk, parameters);
        canal.Step(ShortSubsteps, ChannelTestSolver.Edits(Chain(canal, Sill)), chunks);
        canal.Run(ShortSteps - 1, ShortSubsteps, chunks);
        Assert.True(canal.DitchDepth(PitSide + 1, Row) > 0);

        return canal.State;
    }

    private static void AssertSame(WaterState expected, WaterState actual)
    {
        WaterTestValley.AssertSameState(expected, actual);
        Assert.Equal(expected.ChannelCount, actual.ChannelCount);
        for (var i = 0; i < expected.ChannelCount; i++)
        {
            var face = expected.ChannelFaceAt(i);
            Assert.Equal(face, actual.ChannelFaceAt(i));
            Assert.Equal(expected.ChannelFlowAt(face), actual.ChannelFlowAt(face));
            Assert.Equal(expected.ChannelRemainderAt(face), actual.ChannelRemainderAt(face));
        }
    }

    private static ChannelTestSolver Pit(
        double depth,
        IPartitionRunner? runner = null,
        bool computeEveryChunk = false,
        WaterSolverParameters? parameters = null) =>
        new(
            Shape,
            (x, z) => x < PitSide && z < PitSide ? PitBed : Ground,
            (x, z) => x < PitSide && z < PitSide ? depth : 0,
            parameters,
            runner,
            computeEveryChunk);

    private static IEnumerable<ChannelEdit> Chain(ChannelTestSolver canal, double sill) =>
        Enumerable.Range(PitSide - 1, ChainFaces).Select(
            x => canal.Channel(canal.East(x, Row), x == PitSide - 1 ? OutOfThePit : sill));

    private static void AssertBalance(ChannelTestSolver canal) => Assert.Equal(canal.InitialTotal, canal.Total);
}
