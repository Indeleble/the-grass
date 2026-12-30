using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// What the ditches change in the substeps (obras hidráulicas 012a; ADR-0020 D4): the depth over their floor in the
/// summary of the GPU, and the same N from the planner with both solvers.
/// </summary>
internal static class ChannelSubstepCases
{
    private const int Side = 16;
    private const int ChunkSide = 4;
    private const double Ground = 10;
    private const double PitBed = 9;

    private const int ReadDelay = 3;
    private const int Steps = 3 * ReadDelay;
    private const int RiverRow = 12;

    // A face of 1.77 m under 1 m of water asks for 157 substeps of a step of 60 s (ADR-0020, note on D4).
    private const int DitchFaceCm = 177;
    private const int WidthCm = 50;
    private const double DitchDepthMetres = 1;
    private const int DitchSubsteps = 157;

    // A trench with a ditch beside it, 0.9 m deep and in faces of 1 m, whose mouth is opened last.
    private const int MouthFaceCm = 100;
    private const int MouthRow = 2;
    private const int TrenchX = 2;
    private const int MouthDitchFaces = 4;
    private const double TrenchDepthMetres = 1;
    private const int ElevationPerMetre = 10_000;
    private const double TrenchWaterMetres = 0.95;
    private const double MouthDitchDepthMetres = 0.9;
    private const double CellAreaCm2 = 40_000;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["channel-summary-depth"] = SummaryDepth,
        ["channel-substeps-deep-ditch"] = () => SameSubsteps(river: 0.05, DitchSubsteps, loaded: false),
        ["channel-substeps-deep-river"] = () => SameSubsteps(river: 2, expected: null, loaded: false),
        ["channel-substeps-loaded"] = () => SameSubsteps(river: 0.05, DitchSubsteps, loaded: true),
        ["channel-substeps-new-ditch"] = NewDryDitch,
        ["channel-substeps-late-mouth"] = LateMouth,
    };

    // Still water, so that the two summaries are the same to the unit.
    private static string? SummaryDepth()
    {
        // Cells of a pit under 0.3 m, over its rim of 0.5 m of ditch: the water over the ditch counts too.
        static bool InPit(int x, int z) => (z == 1 && x is 5 or 6 or 13 or 14) || (z == 4 && x is 5 or 6 or 9 or 10);
        var water = new Dictionary<(int X, int Z), int>
        {
            [(1, 1)] = 2_000,
            [(2, 1)] = 2_000,
            [(5, 1)] = 12_000,
            [(6, 1)] = 12_000,

            // 1,001 units in 0.6 m² of ditch: a depth that is not whole, which rounds up.
            [(9, 1)] = 1_001,
            [(10, 1)] = 1_001,

            // As much as the ditch holds, and one unit more.
            [(13, 1)] = 5_000,
            [(14, 1)] = 5_000,
            [(5, 4)] = 5_001,
            [(6, 4)] = 5_001,

            // A ditch no lower than its cell, as the hollow cell of a mouth: all the water is over its floor.
            [(9, 4)] = 800,
            [(10, 4)] = 800,

            // A crossing: its middle cell has half of four faces.
            // Its middle cell holds twice as much, to be level with its neighbours.
            [(1, 6)] = 4_000,
            [(0, 6)] = 2_000,
            [(2, 6)] = 2_000,
            [(1, 5)] = 2_000,
            [(1, 7)] = 2_000,

            // Two ditches in one chunk, the deeper one counts.
            [(8, 8)] = 1_000,
            [(9, 8)] = 1_000,
            [(8, 10)] = 3_000,
            [(9, 10)] = 3_000,

            // Water without a ditch.
            [(13, 13)] = 2_000,
        };
        var valley = ChannelWaterMaps.Valley(
            new GridShape(Side, Side, ChunkSide), (x, z) => InPit(x, z) ? PitBed : Ground,
            (x, z) => water.GetValueOrDefault((x, z)) / (double)CoreValley.UnitsPerMetre, CoreValley.TwinParameters);
        ChannelEdit East(int x, int z, double bed, int width = WidthCm) => ChannelWaterMaps.Channel(
            valley, ChannelWaterMaps.East(valley, x, z), bed, widthCm: width);
        ChannelEdit South(int x, int z, double bed) =>
            ChannelWaterMaps.Channel(valley, ChannelWaterMaps.South(valley, x, z), bed);
        var channels = ChannelWaterMaps.Sorted(
        [
            East(1, 1, 9.5), East(5, 1, 8.5), East(9, 1, 9.5, width: 30),
            East(13, 1, 8.5), East(5, 4, 8.5), East(9, 4, PitBed),
            East(0, 6, 9.5), East(1, 6, 9.5), South(1, 5, 9.5), South(1, 6, 9.5),
            East(8, 8, 9.5), East(8, 10, 9.5),

            // Dry.
            East(13, 9, 9.5),
        ]);

        using var cpu = valley.NewCpu();
        using var gpu = valley.NewGpu();
        var summaries = new List<WaterChunkSummary>();
        foreach (var solver in new IWaterSolver[] { cpu, gpu })
        {
            solver.Load(valley.Start);
            solver.BeginStep(1, new WaterStepInput { ChannelEdits = channels }, 2);
            solver.Advance(2);
            summaries.Add(solver.WaitSummary(1));
        }

        for (var chunk = 0; chunk < valley.Shape.ChunkCount; chunk++)
        {
            var (twin, other) = (summaries[0].At(new TerrainChunk(chunk)), summaries[1].At(new TerrainChunk(chunk)));
            if (twin != other)
            {
                return $"chunk {chunk}: {other.MaxChannelDepthTenthsOfMillimetre} tenths of mm in a ditch on the GPU, "
                    + $"{twin.MaxChannelDepthTenthsOfMillimetre} in the twin (GPU {other}; twin {twin})";
            }
        }

        // The case proves nothing if the twin does not see the depths it is built for.
        var depths = Enumerable.Range(0, valley.Shape.ChunkCount)
            .Select(chunk => summaries[0].At(new TerrainChunk(chunk)).MaxChannelDepthTenthsOfMillimetre)
            .Where(depth => depth > 0).ToArray();

        return depths.SequenceEqual([2_000, 6_750, 1_669, 5_000, 2_000, 5_001, 200, 3_000])
            ? null
            : $"the twin sees other depths: {string.Join(", ", depths)}";
    }

    // A ditch dug dry counts its depth until the summary knows it, and then nothing, the same with both solvers and
    // after saving midway (obras hidráulicas 051).
    private static string? NewDryDitch()
    {
        var (valley, channels) = RiverAndDitch(river: 0.05, ditchWater: false);
        var cells = SubstepsOfTheCells(valley);
        using var cpu = valley.NewCpu();
        using var gpu = valley.NewGpu();
        var (twin, _) = Run(cpu, valley, Start(valley), channels);
        var (other, _) = Run(gpu, valley, Start(valley), channels);

        // Saved by each solver after the first step, with the ditch still new, and loaded by the other.
        var (_, fromTheTwin) = RunInputs(cpu, valley, Start(valley), [channels]);
        var (_, fromTheGpu) = RunInputs(gpu, valley, Start(valley), [channels]);
        var (loaded, _) = Run(gpu, valley, fromTheTwin, channels);
        var (loadedByTheTwin, _) = Run(cpu, valley, fromTheGpu, channels);
        GD.Print($"N without ditches {cells}; twin {string.Join(" ", twin)}; GPU {string.Join(" ", other)}; "
            + $"GPU loaded {string.Join(" ", loaded)}; twin loaded {string.Join(" ", loadedByTheTwin)}");

        var expected = Enumerable.Range(0, Steps).Select(step => step < ReadDelay ? DitchSubsteps : cells).ToArray();

        return !twin.SequenceEqual(expected) ? $"N of the twin {string.Join(" ", twin)}"
            : !other.SequenceEqual(expected) ? $"N of the GPU {string.Join(" ", other)}"
            : !loaded.Take(Steps - 1).SequenceEqual(expected.Skip(1)) ? $"N once loaded {string.Join(" ", loaded)}"
            : !loadedByTheTwin.SequenceEqual(loaded) ? $"N saved by the GPU {string.Join(" ", loadedByTheTwin)}"
            : null;
    }

    // The mouth opened when the summary has long brought the dry ditch: what limits its hollow is the still water of the
    // trench in the summary of each solver. Saved by the GPU with the mouth still new, it goes on the same.
    private static string? LateMouth()
    {
        var valley = ChannelWaterMaps.Valley(
            new GridShape(Side, Side, ChunkSide),
            (x, z) => z == MouthRow && x == TrenchX ? Ground - TrenchDepthMetres : Ground,
            (x, z) => z == MouthRow && x == TrenchX ? TrenchWaterMetres : 0, CoreValley.TwinParameters);
        var faces = Enumerable.Range(TrenchX, MouthDitchFaces).Select(x => ChannelWaterMaps.Channel(
            valley, ChannelWaterMaps.East(valley, x, MouthRow), Ground - MouthDitchDepthMetres, MouthFaceCm, WidthCm))
            .ToArray();
        ChannelEdit[][] before = [faces[1..], .. Enumerable.Repeat(Array.Empty<ChannelEdit>(), ReadDelay)];
        ChannelEdit[][] after = [.. Enumerable.Repeat(Array.Empty<ChannelEdit>(), ReadDelay - 1)];
        using var cpu = valley.NewCpu();
        using var gpu = valley.NewGpu();
        var (twin, _) = RunInputs(cpu, valley, Start(valley), [.. before, faces[..1], .. after]);
        var (other, _) = RunInputs(gpu, valley, Start(valley), [.. before, faces[..1], .. after]);
        var (_, saved) = RunInputs(gpu, valley, Start(valley), [.. before, faces[..1]]);
        ChannelEdit[][] rest = [faces, .. after[1..]];
        var (twinLoaded, _) = RunInputs(cpu, valley, saved, rest);
        var (loaded, _) = RunInputs(gpu, valley, saved, rest);
        GD.Print($"twin {string.Join(" ", twin)}; GPU {string.Join(" ", other)}; saved by the GPU: twin "
            + $"{string.Join(" ", twinLoaded)}, GPU {string.Join(" ", loaded)}");

        var units = (int)(TrenchDepthMetres * ElevationPerMetre);
        var full = WaterSubstepPlanner.Plan(
            valley.StartSummary(), valley.Parameters, MouthFaceCm, new NewDitchDepth(0, 0, units));
        var expected = Enumerable.Repeat(full, ReadDelay).ToArray();

        return full <= SubstepsOfTheCells(valley) ? $"the mouth does not rule: {full}"
            : !twin.Skip(before.Length).SequenceEqual(expected) ? $"N of the twin {string.Join(" ", twin)}; {full}"
            : !other.SequenceEqual(twin) ? $"N of the GPU {string.Join(" ", other)}"
            : !twinLoaded.SequenceEqual(expected.Skip(1)) ? $"N of the twin loaded {string.Join(" ", twinLoaded)}"
            : !loaded.SequenceEqual(expected.Skip(1)) ? $"N of the GPU loaded {string.Join(" ", loaded)}"
            : null;
    }

    // Both solvers under the simulation, which plans each step with the summary of R steps back.
    private static string? SameSubsteps(double river, int? expected, bool loaded)
    {
        var (valley, channels) = RiverAndDitch(river);
        var cells = SubstepsOfTheCells(valley);
        using var cpu = valley.NewCpu();
        using var gpu = valley.NewGpu();
        var snapshot = Start(valley);
        if (loaded)
        {
            // A game saved once its summaries are those of the ditch.
            var (_, saved) = Run(cpu, valley, snapshot, channels);
            snapshot = saved;
        }

        var (twin, _) = Run(cpu, valley, snapshot, channels);
        var (other, _) = Run(gpu, valley, snapshot, channels);
        GD.Print($"N without ditches {cells}; twin {string.Join(" ", twin)}; GPU {string.Join(" ", other)}");

        var last = expected ?? cells;

        return !twin.SequenceEqual(other) ? $"N of the GPU {string.Join(" ", other)}; twin {string.Join(" ", twin)}"
            : twin[^1] != last ? $"N is {twin[^1]}; {last} expected"
            : expected is null && twin.Any(substeps => substeps != cells) ? $"the deep river does not rule: {cells}"
            : null;
    }

    // The first input after a new game or a load brings the whole table.
    private static (List<int> Substeps, WaterSnapshot End) Run(
        IWaterSolver solver, CoreValley valley, WaterSnapshot start, ChannelEdit[] channels) =>
        RunInputs(solver, valley, start, [channels, .. Enumerable.Repeat(Array.Empty<ChannelEdit>(), Steps - 1)]);

    // As many steps as inputs.
    private static (List<int> Substeps, WaterSnapshot End) RunInputs(
        IWaterSolver solver, CoreValley valley, WaterSnapshot start, ChannelEdit[][] inputs)
    {
        var recorder = new RecordingSolver(solver);
        var water = new WaterSimulation(recorder, valley.Parameters, start);
        foreach (var channels in inputs)
        {
            water.BeginStep(new WaterStepInput { ChannelEdits = channels });
            while (water.Advance(int.MaxValue) > 0)
            {
            }
        }

        return (recorder.Substeps, water.Export());
    }

    private static WaterSnapshot Start(CoreValley valley) =>
        WaterSnapshot.Initial(valley.Start, valley.StartSummary(), ReadDelay);

    private static int SubstepsOfTheCells(CoreValley valley) =>
        WaterSubstepPlanner.Plan(valley.StartSummary(), valley.Parameters);

    // A still river in a trough and, apart from it, a face of ditch full to the brim.
    private static (CoreValley Valley, ChannelEdit[] Channels) RiverAndDitch(double river, bool ditchWater = true)
    {
        var full = DitchFaceCm * WidthCm * DitchDepthMetres / CellAreaCm2;
        var valley = ChannelWaterMaps.Valley(
            new GridShape(Side, Side, ChunkSide), (_, z) => z == RiverRow ? Ground - 2.5 : Ground,
            (x, z) => z == RiverRow ? river : ditchWater && z == 2 && x is 2 or 3 ? full : 0,
            CoreValley.TwinParameters);
        var ditch = ChannelWaterMaps.Channel(
            valley, ChannelWaterMaps.East(valley, 2, 2), Ground - DitchDepthMetres, DitchFaceCm, WidthCm);

        return (valley, [ditch]);
    }
}
