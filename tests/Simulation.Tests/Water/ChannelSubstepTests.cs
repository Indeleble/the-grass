using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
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

    // The chunk next to a new ditch, whose water is only a film, reads it too: its summary is made again, as that
    // of a loaded game. One unit of water in the ditch of 1 m² of a face of 0.5 m: 0.1 mm over its floor.
    [Fact]
    public void Summary_OfTheChunkNextToANewDitch_ReadsIt()
    {
        using var canal = new ChannelTestSolver(Small, (_, _) => 10, (x, z) => x == 4 && z == 1 ? 0.000025 : 0);
        canal.Step(1);
        canal.Step(1);

        var summary = canal.Step(1, Ditch(canal, canal.East(3, 1), widthCm: 50));

        Assert.Equal(1, summary.At(new TerrainChunk(1)).MaxChannelDepthTenthsOfMillimetre);
    }

    // The same film once its chunk is no longer computed: it is still in the ditch.
    [Fact]
    public void Summary_OfADitchLeftOut_StillReadsIt()
    {
        using var canal = new ChannelTestSolver(Small, (_, _) => 10, (x, z) => x == 4 && z == 1 ? 0.000025 : 0);
        canal.Step(1, Ditch(canal, canal.East(3, 1), widthCm: 50));

        var summary = canal.Step(1);

        Assert.Empty(canal.Solver.ActiveChunkList());
        Assert.Equal(1, summary.At(new TerrainChunk(1)).MaxChannelDepthTenthsOfMillimetre);
    }

    // 0.1 L in a ditch of 2 m²: 0.05 mm, which would read as dry if rounded down.
    [Fact]
    public void Summary_OfLessThanAUnitInTheDitch_RoundsUp()
    {
        using var canal = new ChannelTestSolver(Small, (_, _) => 10, (x, z) => x == 1 && z == 1 ? 0.000025 : 0);

        var summary = canal.Step(1, Ditch(canal, canal.East(1, 1)));

        Assert.Equal(1, summary.At(new TerrainChunk(0)).MaxChannelDepthTenthsOfMillimetre);
    }

    // ceil(60 s × √(9.81 × h) / (0.85 × 0.8 × L)): the factor of the channel, not that of the surface.
    [Theory]
    [InlineData(1_000, 5_000, FaceCm, 139)]
    [InlineData(2_500, 10_000, FaceCm, 197)]
    [InlineData(1_000, 5_000, 200, 98)]
    // The river deeper than the ditch: the surface rules, as without ditches.
    [InlineData(10_000, 5_000, FaceCm, 158)]
    // Without a channel face there is no N₂, whatever a summary of R steps before says.
    [InlineData(1_000, 5_000, 0, 50)]
    public void Plan_TakesTheGreaterOfSurfaceAndChannel(int depth, int channelDepth, int shortestCm, int expected) =>
        Assert.Equal(
            expected, WaterSubstepPlanner.Plan(Summary(depth, channelDepth), WaterTestValley.Parameters, shortestCm));

    // Obras hidráulicas 048: a face of 1 cm of a full ditch of 1.2 m, beside a river of 1 m, takes the substeps of one
    // of 1 m: 303 with the factor of the channel (243 without it), and not the 30,274 of its 1 cm.
    [Fact]
    public void Plan_WithAFaceOfOneCentimetre_TakesTheSubstepsOfTheMinimum()
    {
        var row = new FaceChannelRow(new FaceIndex(18), 50, 12_000, 10, 1_000, false);
        var shortest = ChannelQuantisation.Of(row, 100).LengthCm;

        Assert.Equal(
            303, WaterSubstepPlanner.Plan(Summary(10_000, 12_000), WaterTestValley.Parameters, shortest));
    }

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
        Assert.Equal(139, Substeps(water, new WaterStepInput { ChannelEdits = [new(face, channel)] }));
        Assert.Equal(139, Substeps(water, new WaterStepInput()));
        Assert.Equal(50, Substeps(water, new WaterStepInput { ChannelEdits = [ChannelEdit.Removal(face)] }));
    }

    // The second edit is beyond the map: the solver refuses the whole step, and the first one is not put either.
    [Fact]
    public void ARejectedStep_LeavesTheTableAsItWas()
    {
        using var solver = NewSolver();
        var water = Simulation(solver, Summary(1_000, 5_000, Small.ChunkCount));
        var channel = new ChannelFace(50, 3_000, FaceCm, 1_000, false);
        var refused = new WaterStepInput
        {
            ChannelEdits = [new(new FaceIndex(18), channel), new(new FaceIndex(Small.FaceCount), channel)],
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => water.BeginStep(refused));

        Assert.Equal(50, Substeps(water, new WaterStepInput()));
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

        Assert.Equal(139, Substeps(water, both));
        Assert.Equal(
            98, Substeps(water, new WaterStepInput { ChannelEdits = [ChannelEdit.Removal(new FaceIndex(20))] }));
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

    // The marker of the depths with every depth at 0: it would not be read back as the same bytes.
    [Fact]
    public void Summary_MarkedWithoutAnyChannelDepth_IsRefused()
    {
        const int header = sizeof(long) + sizeof(long) + sizeof(int);
        const int chunkBytes = 24;
        var bytes = Saved(Summary(1_000, 5_000, Small.ChunkCount));
        for (var chunk = 0; chunk < Small.ChunkCount; chunk++)
        {
            bytes.AsSpan(header + (chunk * chunkBytes) + chunkBytes - sizeof(int), sizeof(int)).Clear();
        }

        var error = Assert.Throws<InvalidDataException>(() => Read(bytes));

        Assert.Contains("channel depth", error.Message, StringComparison.Ordinal);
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

    // A ditch 1 m wide with 1 m of water, falling 0.001 as that of obras 009, shut at both ends and with no other
    // water: N₂ rules, no wave crosses a face in a substep and nothing spills. For 2 h, as without the factor of the
    // channel the swing takes about an hour to pass a Courant number of 1, and then throws water onto the field.
    [Fact]
    public void ADeepDitchAsTheDeepestWater_KeepsTheCourantNumberUnderOne()
    {
        const int fallPerCell = 20;
        const int row = 10;
        var shape = new GridShape(64, 16, 16);
        using var canal = new ChannelTestSolver(
            shape,
            (x, _) => 10 - (fallPerCell * x / (double)ChannelTestSolver.ElevationPerMetre),
            (x, z) => z == row && x is >= 1 and <= 61 ? 1.41 / 4 : 0);
        var faces = Enumerable.Range(1, 60).Select(x => canal.East(x, row)).ToArray();
        var summary = canal.Step(200, ChannelTestSolver.Edits(faces.Select(face => canal.Channel(
            face, (canal.FaceGround(face) / (double)ChannelTestSolver.ElevationPerMetre) - 1.2, 100, FaceCm))));
        var worst = 0.0;
        var spilt = 0L;
        for (var step = 0; step < 120; step++)
        {
            var substeps = WaterSubstepPlanner.Plan(summary, canal.Parameters, FaceCm);
            Assert.True(substeps > WaterSubstepPlanner.Plan(summary, canal.Parameters));

            canal.Solver.BeginStep(1_000 + step, new WaterStepInput(), substeps);
            for (var i = 0; i < substeps; i++)
            {
                var depths = faces.Select(face => DepthInChannel(canal, face, fallPerCell)).ToArray();
                canal.Solver.Advance(1);
                worst = Math.Max(worst, faces.Select((face, k) => Courant(canal, face, depths[k], substeps)).Max());
            }

            summary = canal.Solver.WaitSummary(1_000 + step);
            spilt = Math.Max(spilt, OutsideTheDitches(canal));
        }

        Assert.Equal(0, spilt);
        Assert.InRange(worst, 0.5, 1.0);
        Assert.Equal(canal.InitialTotal, canal.Total);
    }

    private static long OutsideTheDitches(ChannelTestSolver canal) => Enumerable.Range(0, canal.Shape.CellCount)
        .Select(cell => new CellIndex(cell))
        .Where(cell => !canal.Solver.Ditches.TryGet(cell, out _))
        .Sum(cell => (long)canal.Solver.Current.WaterAt(cell));

    // (|u| + √(g h)) · dt / L of a face with channel, its flow being per metre of width.
    private static double Courant(ChannelTestSolver canal, FaceIndex face, double depth, int substeps)
    {
        var speed = Math.Abs(canal.Solver.Current.ChannelFlowAt(face)) / depth;

        return (speed + Math.Sqrt(9.81 * depth)) * 60 / substeps / (FaceCm / 100.0);
    }

    // The higher of the two surfaces over the floor of the channel of an east face, in metres.
    private static double DepthInChannel(ChannelTestSolver canal, FaceIndex face, int fallPerCell)
    {
        long Surface(int cell)
        {
            var x = cell % canal.Shape.WidthCells;
            var bed = (long)((10 * ChannelTestSolver.ElevationPerMetre) - (fallPerCell * x))
                * WaterKernelCoefficients.UnitsPerElevationUnit;
            var water = canal.Solver.Current.WaterAt(new CellIndex(cell));

            return canal.Solver.Ditches.TryGet(new CellIndex(cell), out var ditch)
                ? DitchLevel.Surface(bed, water, ditch)
                : bed + water;
        }

        Assert.True(canal.Solver.TryGetChannel(face, out var channel));
        var cell = face.Value / 2;
        var floor = (long)(canal.FaceGround(face) - channel.BedUnits)
            * WaterKernelCoefficients.UnitsPerElevationUnit;

        return (Math.Max(Surface(cell), Surface(cell + 1)) - floor) * WaterKernelCoefficients.UnitDepthMetres;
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
