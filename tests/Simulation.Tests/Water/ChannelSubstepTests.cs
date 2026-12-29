using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The substeps of a step with ditches (obras hidráulicas 010; ADR-0020 D4).</summary>
public sealed class ChannelSubstepTests
{
    private const int FaceCm = 141;

    private static readonly GridShape Small = new(8, 8, 4);

    // 0.2 m over the floor of a ditch of 2 m², which a cell of 4 m² reads as 0.1 m.
    [Fact]
    public void Summary_TellsTheWaterOverTheFloorOfTheDitch()
    {
        using var canal = new ChannelTestSolver(Small, (_, _) => 10, (x, z) => z == 1 && x is 1 or 2 ? 0.1 : 0);

        var summary = canal.Step(1, Ditch(canal, canal.East(1, 1)));

        Assert.Equal(2_000, summary.At(new TerrainChunk(0)).MaxChannelDepthTenthsOfMillimetre);
        Assert.Equal(0, summary.At(new TerrainChunk(3)).MaxChannelDepthTenthsOfMillimetre);
    }

    [Fact]
    public void Summary_WithoutDitches_HasNoChannelDepth()
    {
        using var canal = new ChannelTestSolver(Small, (_, _) => 10, (_, _) => 0.1);

        var summary = canal.Step(1);

        Assert.All(
            Enumerable.Range(0, Small.ChunkCount),
            chunk => Assert.Equal(0, summary.At(new TerrainChunk(chunk)).MaxChannelDepthTenthsOfMillimetre));
    }

    // A chunk left out keeps its summary, and a ditch from the chunk next to it changes what it reads: a loaded
    // game computes it again, so the game that was not cut must too. 0.1 mm over the cell is a film; in the ditch of
    // 1 m² of one face of 0.5 m it is 0.4 mm.
    [Fact]
    public void Summary_OfAChunkLeftOut_FollowsANewDitch()
    {
        using var canal = new ChannelTestSolver(Small, (_, _) => 10, (x, z) => x == 4 && z == 1 ? 0.0001 : 0);
        canal.Step(1);
        canal.Step(1);

        var summary = canal.Step(1, Ditch(canal, canal.East(3, 1), widthCm: 50));

        Assert.Equal(4, summary.At(new TerrainChunk(1)).MaxChannelDepthTenthsOfMillimetre);
    }

    // ceil(60 s × √(9.81 × h) / (0.85 × L)), without the factor of the surface.
    [Theory]
    [InlineData(1_000, 5_000, FaceCm, 111)]
    [InlineData(2_500, 10_000, FaceCm, 157)]
    [InlineData(1_000, 5_000, 200, 79)]
    // The river deeper than the ditch: the surface rules, as without ditches.
    [InlineData(10_000, 5_000, FaceCm, 158)]
    // Without a channel face there is no N₂, whatever a summary of R steps before says.
    [InlineData(1_000, 5_000, 0, 50)]
    public void Plan_TakesTheGreaterOfSurfaceAndChannel(int depth, int channelDepth, int shortestCm, int expected) =>
        Assert.Equal(
            expected, WaterSubstepPlanner.Plan(Summary(depth, channelDepth), WaterTestValley.Parameters, shortestCm));

    [Fact]
    public void Plan_OfADryMapWithChannels_TakesTheMinimum() =>
        Assert.Equal(2, WaterSubstepPlanner.Plan(Summary(0, 0), WaterTestValley.Parameters, FaceCm));

    // The length is that of the step under way; the depth, that of the summary of R steps before.
    [Fact]
    public void AChannelPutOrRemoved_CountsFromItsOwnStep()
    {
        using var solver = NewSolver();
        var water = Simulation(solver, Summary(1_000, 5_000, Small.ChunkCount));
        var face = new FaceIndex(18);
        var channel = new ChannelFace(50, 3_000, FaceCm, 1_000, false);

        Assert.Equal(50, Substeps(water, new WaterStepInput()));
        Assert.Equal(111, Substeps(water, new WaterStepInput { ChannelEdits = [new(face, channel)] }));
        Assert.Equal(111, Substeps(water, new WaterStepInput()));
        Assert.Equal(50, Substeps(water, new WaterStepInput { ChannelEdits = [ChannelEdit.Removal(face)] }));
    }

    // Of two lengths the shorter one rules, and the longer one again once it goes.
    [Fact]
    public void TheShortestFaceOfTheTable_Rules()
    {
        using var solver = NewSolver();
        var water = Simulation(solver, Summary(1_000, 5_000, Small.ChunkCount));
        var shorter = new ChannelFace(50, 3_000, FaceCm, 1_000, false);
        var longer = shorter with { LengthCm = 200 };

        var both = new WaterStepInput { ChannelEdits = [new(new FaceIndex(18), longer), new(new FaceIndex(20), shorter)] };

        Assert.Equal(111, Substeps(water, both));
        Assert.Equal(
            79, Substeps(water, new WaterStepInput { ChannelEdits = [ChannelEdit.Removal(new FaceIndex(20))] }));
    }

    [Fact]
    public void Loading_ForgetsTheFaces_UntilTheTableComesAgain()
    {
        using var solver = NewSolver();
        var water = Simulation(solver, Summary(1_000, 5_000, Small.ChunkCount));
        var channel = new ChannelFace(50, 3_000, FaceCm, 1_000, false);
        Substeps(water, new WaterStepInput { ChannelEdits = [new(new FaceIndex(18), channel)] });

        water.Load(WaterSnapshot.Initial(new WaterState(Small), Summary(1_000, 5_000, Small.ChunkCount), 8));

        Assert.Equal(50, Substeps(water, new WaterStepInput()));
    }

    // A summary of main has no channel depth: its bytes are read as before and read back the same.
    [Fact]
    public void Summary_WithoutChannelDepth_IsSavedAsBefore()
    {
        var plain = Summary(1_000, 0, Small.ChunkCount);

        var bytes = Saved(plain);

        Assert.Equal(sizeof(long) + sizeof(int) + (Small.ChunkCount * 20) + (4 * 2) + (8 * 2), bytes.Length);
        Assert.Equal(0, Read(bytes).At(new TerrainChunk(0)).MaxChannelDepthTenthsOfMillimetre);
    }

    [Fact]
    public void Summary_WithChannelDepth_IsReadBack()
    {
        var bytes = Saved(Summary(1_000, 5_000, Small.ChunkCount));

        var read = Read(bytes);

        Assert.Equal(5_000, read.At(new TerrainChunk(3)).MaxChannelDepthTenthsOfMillimetre);
        Assert.Equal(bytes, Saved(read));
    }

    // Through the hash and the save, with the pending summaries and the published one.
    [Fact]
    public void ADitchWithWater_SavedAndLoaded_GoesOnWithTheSameHash()
    {
        var state = new WaterState(Small);
        for (var cell = 0; cell < Small.CellCount; cell++)
        {
            state.SetWater(new CellIndex(cell), 2_000);
        }

        using var uncut = new TestWorld(state: state);
        uncut.PlaceChannels(new FaceChannelRow(new FaceIndex(18), 50, 3_000, 1_410, 1_000, false));
        uncut.Run(12);
        Assert.True(uncut.Simulation.Published!.At(new TerrainChunk(0)).MaxChannelDepthTenthsOfMillimetre > 0);

        using var loaded = new TestWorld();
        loaded.PlaceChannels(new FaceChannelRow(new FaceIndex(18), 50, 3_000, 1_410, 1_000, false));
        loaded.Load(SavableStateRoundTrip.Exported(uncut.Water.State), uncut.CompletedSteps);
        Assert.Equal(uncut.Hash(), loaded.Hash());

        uncut.Run(12);
        loaded.Run(12);

        Assert.Equal(uncut.Hash(), loaded.Hash());
    }

    // The case of the review of obras 009: 60 faces of 1.41 m, 0.5 m wide and 0.3 m deep on flat ground, fed
    // with 30 L a step (0.5 L/s), no other water. 31-32 mm with 12 times the substeps.
    [Fact]
    public void AFedDitchAsTheDeepestWater_DoesNotSwing()
    {
        var shape = new GridShape(64, 64, 16);
        using var canal = new ChannelTestSolver(shape, (_, z) => z > 40 ? 9 : 10);
        var faces = Enumerable.Range(1, 60).Select(x => canal.East(x, 10)).ToArray();
        var summary = canal.Step(200, ChannelTestSolver.Edits(faces.Select(face => canal.Channel(face, 9.7, 50, FaceCm))));
        var fed = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(shape.IndexOf(new GridCell(1, 10)), 300)],
            Outlets = [shape.IndexOf(new GridCell(61, 10))],
        };
        var levels = new List<double>();
        var outflow = 0L;
        for (var step = 0; step < 600; step++)
        {
            summary = canal.Step(WaterSubstepPlanner.Plan(summary, canal.Parameters, FaceCm), fed);
            outflow += summary.OutflowUnits;
            if (step >= 300)
            {
                levels.Add(canal.DitchDepth(20, 10));
            }
        }

        Assert.InRange(levels.Min(), 0.030, 0.033);
        Assert.InRange(levels.Max(), 0.030, 0.033);
        Assert.Equal(0, (600L * 300) - outflow - canal.Total);
    }

    private static WaterStepInput Ditch(ChannelTestSolver canal, FaceIndex face, int widthCm = 100) =>
        ChannelTestSolver.Edits([canal.Channel(face, 9.7, widthCm)]);

    private static WaterChunkSummary Summary(int depth, int channelDepth, int chunks = 1) =>
        new(0, Enumerable.Repeat(new ChunkWater(depth, 0, 0, new Elevation(0), channelDepth), chunks).ToArray());

    private static byte[] Saved(WaterChunkSummary summary)
    {
        var writer = new CanonicalWriter();
        WaterSectionFormat.WriteSummary(writer, summary);

        return writer.WrittenBytes.ToArray();
    }

    private static WaterChunkSummary Read(byte[] bytes) =>
        WaterSectionFormat.ReadSummary(new CanonicalReader(bytes), Small);

    private static CpuWaterSolver NewSolver()
    {
        var bed = new Elevation[Small.CellCount];
        Array.Fill(bed, new Elevation(100_000));

        return new CpuWaterSolver(Small, bed, WaterTestValley.Parameters, WaterTestValley.Runner);
    }

    private static WaterSimulation Simulation(CpuWaterSolver solver, WaterChunkSummary initial) =>
        new(solver, WaterTestValley.Parameters, WaterSnapshot.Initial(new WaterState(Small), initial, 8));

    private static int Substeps(WaterSimulation water, WaterStepInput input)
    {
        water.BeginStep(input);
        var run = 1;
        while (water.Advance(1) > 0)
        {
            run++;
        }

        return run;
    }
}
