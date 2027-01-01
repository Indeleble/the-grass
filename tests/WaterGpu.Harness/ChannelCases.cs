using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The channels on the GPU (obras hidráulicas 011): the table that goes up and the channel flows that cross it,
/// against the twin fed with the same inputs. The valley of the flows is a pool, where the channels keep flowing: on
/// dry ground both solvers put them at rest and any flow lost on the way would go unseen.
/// </summary>
internal static class ChannelCases
{
    private const int Substeps = 3;
    private const int Edits = 100;
    private const int BedUnits = 1_000;

    // The pool of the flows, and how far apart the solvers may be there: those of one step (ChannelPair).
    private const double PoolMetres = 0.5;
    // Short enough for no cell to give its quarter: that cap is a whole number, where a float may round a unit away.
    private const int PoolStepSeconds = 1;
    private const int PoolUnits = 2;
    private const double PoolFlow = 5e-4;

    private static readonly GridShape Shape = new(64, 64, 16);
    private static readonly GridShape WideShape = new(2_048, 2_048, 16);
    private static readonly ChannelFace Ditch = new(50, 3_000, 200, 1_000, false);

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["new-solver-dry"] = NewSolverIsDry,
        ["channel-table"] = Table,
        ["channel-flows"] = FlowsThroughTheGpu,
        ["channel-flow-removed"] = () => FlowsAfter(ChannelEdit.Removal(First)),
        ["channel-flow-shut"] = () => FlowsAfter(new ChannelEdit(First, Ditch with { OpeningPermille = 0 })),
        ["channel-flow-first-input"] = FirstInputWithoutARow,
        ["channel-flow-first-input-shut"] = FirstInputWithAShutFace,
        ["channel-table-load"] = LoadForgetsTheTable,
        ["channel-flow-moved"] = FlowsAfterTheBlocksMove,
        ["channel-bytes"] = Bytes,
        ["channel-cost"] = Cost,
        ["channel-memory"] = Memory,
    };

    private static FaceIndex First => new(0);

    private static FaceIndex Second => new(2 * 65);

    // As the twin: what a solver that has loaded nothing holds is no water, whatever was on the device before.
    private static string? NewSolverIsDry()
    {
        var wet = new WaterState(Shape);
        for (var cell = 0; cell < Shape.CellCount; cell++)
        {
            wet.SetWater(new CellIndex(cell), int.MaxValue / 2);
        }

        using (var used = new GpuWaterSolver(Shape, FlatBed(), HarnessCases.Parameters))
        {
            used.Load(wet);
        }

        using var gpu = new GpuWaterSolver(Shape, FlatBed(), HarnessCases.Parameters);

        return HarnessCases.Difference(new WaterState(Shape), gpu.ExportState(), "a new solver");
    }

    // The table read back from the buffers is that of the twin, after 100 shuffled edits over several steps.
    private static string? Table()
    {
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        var random = new Random(11);
        var step = 0;
        foreach (var batch in Enumerable.Range(0, Edits).Select(_ => RandomEdit(random)).Chunk(10))
        {
            var edits = batch.GroupBy(edit => edit.Face.Value).Select(group => group.Last())
                .OrderBy(edit => edit.Face.Value).ToArray();
            step++;
            Step(cpu, step, edits);
            Step(gpu, step, edits);
        }

        var expected = TableOf(cpu);
        var actual = gpu.ReadChannelTable();

        return expected.SequenceEqual(actual)
            ? Difference(cpu.ExportState(), gpu.ExportState())
            : $"{actual.Count} faces on the GPU, {expected.Length} in the twin, or one differs";
    }

    // What is loaded comes back bit for bit before the first step; after it has been through the buffers, as the
    // twin.
    private static string? FlowsThroughTheGpu()
    {
        using var gpu = NewGpu();
        var loaded = TwoChannels();
        gpu.Load(loaded);
        var before = Difference(loaded, gpu.ExportState());

        return before ?? AsTheTwin(BothRows());
    }

    private static string? FlowsAfter(ChannelEdit edit) =>
        AsTheTwin(BothRows(), [edit]);

    private static string? FirstInputWithoutARow() =>
        AsTheTwin([new ChannelEdit(Second, Ditch)], [new ChannelEdit(First, Ditch)]);

    // A gate shut between the last step and the save: the table that comes back already has it shut.
    private static string? FirstInputWithAShutFace() =>
        AsTheTwin([new ChannelEdit(First, Ditch with { OpeningPermille = 0 }), new ChannelEdit(Second, Ditch)]);

    // Both solvers loaded with the pool and the two flows, and fed the same steps.
    private static string? AsTheTwin(params ChannelEdit[][] steps)
    {
        var pool = Pool();
        using var cpu = pool.NewCpu();
        using var gpu = pool.NewGpu();
        cpu.Load(pool.Start);
        gpu.Load(pool.Start);
        for (var step = 1; step <= steps.Length; step++)
        {
            Step(cpu, step, steps[step - 1]);
            Step(gpu, step, steps[step - 1]);
        }

        var (twin, other) = (cpu.ExportState(), gpu.ExportState());
        var gap = ChannelPair.CellGap(twin, other);
        var flow = ChannelPair.FlowGapOf(twin, other);

        return ChannelPair.ChannelsOf(twin).All(channel => channel.Flow == 0) ? "no channel flows: the case proves nothing"
            : gap <= PoolUnits && flow <= PoolFlow ? null
            : $"{gap} units apart in a cell, "
                + (flow is null ? "other faces with channel" : $"{flow:E2} m²/s apart in a channel");
    }

    private static CoreValley Pool()
    {
        var pool = ChannelWaterMaps.Valley(
            Shape, (_, _) => BedUnits / 10_000.0, (_, _) => PoolMetres,
            HarnessCases.Parameters with { StepSeconds = PoolStepSeconds });
        var (faces, bits, remainders) = TwoFlows();
        pool.Start.LoadChannelsFrom(faces, bits, remainders);

        return pool;
    }

    private static (int[] Faces, uint[] Bits, int[] Remainders) TwoFlows() =>
        ([First.Value, Second.Value], [0x3E00_0000, 0xBD80_0000], [1_234, -5_678]);

    // What reads the buffers between a load and its first step finds no ditch of the game before.
    private static string? LoadForgetsTheTable()
    {
        using var gpu = NewGpu();
        Step(gpu, 1, new ChannelEdit(First, Ditch));
        gpu.Load(new WaterState(Shape));
        var left = gpu.ReadChannelTable().Count;

        return left == 0 ? null : $"{left} faces on the GPU after loading a state without a step; 0 expected";
    }

    // New cells before and after the ones with flow, in the same chunk and in enough others for the buffers to grow.
    private static string? FlowsAfterTheBlocksMove()
    {
        var more = Enumerable.Range(0, 2_000).Select(i => new ChannelEdit(new FaceIndex((i * 4) + 4), Ditch))
            .Where(edit => edit.Face != Second).ToArray();

        return AsTheTwin(BothRows(), [.. more.Take(20)], [.. more.Skip(20)]);
    }

    // An isolated edit uploads no more than its chunk and those within 2 cells; after a load, everything.
    private static string? Bytes()
    {
        const int header = GpuChannelRecords.HeaderWords * sizeof(uint);
        const int record = GpuChannelRecords.RecordWords * sizeof(uint);
        using var gpu = NewGpu();
        var line = Enumerable.Range(0, 40).Select(x => new ChannelEdit(new FaceIndex((520 + x) * 2), Ditch)).ToArray();
        gpu.Load(new WaterState(Shape));
        Step(gpu, 1, line);
        var all = gpu.ChannelBytesUploaded;
        Step(gpu, 2, new ChannelEdit(new FaceIndex(((40 * 64) + 40) * 2), Ditch));
        var one = gpu.ChannelBytesUploaded;
        Step(gpu, 3);
        var none = gpu.ChannelBytesUploaded;

        // Waits for the GPU: a read still in flight when the engine quits crashes it (TD-514).
        gpu.ReadChannelTable();
        var expected = (Shape.ChunkCount * header) + (41 * record);
        GD.Print($"channel-bytes: {all} after a load, {one} for one edit, {none} without edits");

        return all != expected ? $"{all} bytes after a load; {expected} expected"
            : one is <= 0 or > header + (2 * record) ? $"{one} bytes for one edit in an empty chunk"
            : none != 0 ? $"{none} bytes without edits"
            : null;
    }

    // ADR-0020, criterion 5: a datum, never a condition. On an empty map no record moves; among 2,000 ditches the
    // blocks do, and the first edits after a load also make the buffers grow.
    private static string? Cost()
    {
        using var empty = NewGpu();
        Step(empty, 1);
        PrintCost(empty, 2, "an empty map", Enumerable.Range(0, Edits).Select(i => new FaceIndex(i * 80)));

        using var full = NewWideGpu();
        BeginAndRead(full, 1, Ditches(2_000));
        PrintCost(full, 2, "2,000 ditches, the buffers grow", Beside(0));
        PrintCost(full, 3, "2,000 ditches, edits all over the map", Beside(1));
        PrintCost(full, 4, "2,000 ditches, one that crosses 10", Enumerable.Range(0, Edits)
            .Select(z => new FaceIndex((((z * WideShape.WidthCells) + 50) * 2) + 1)));

        return null;
    }

    // CA-46, as data: ditches of 100 faces in a row, spread over a map of 4 km, also once the buffers have grown.
    private static string? Memory()
    {
        foreach (var ditches in (int[])[0, 200, 2_000])
        {
            using var gpu = NewWideGpu();
            gpu.Load(new WaterState(WideShape));
            var milliseconds = BeginAndRead(gpu, 1, Ditches(ditches));
            var loaded = gpu.ChannelBytesAllocated;
            BeginAndRead(gpu, 2, [.. Beside(0).Select(face => new ChannelEdit(face, Ditch))]);
            GD.Print($"channel-memory: {ditches} ditches, {loaded / 1e6:F2} MB, first step after a load "
                + $"{milliseconds:F0} ms; {gpu.ChannelBytesAllocated / 1e6:F2} MB after {Edits} more edits");
        }

        return null;
    }

    private static void PrintCost(GpuWaterSolver gpu, long step, string where, IEnumerable<FaceIndex> faces)
    {
        var edits = faces.Select(face => new ChannelEdit(face, Ditch)).ToArray();
        var milliseconds = BeginAndRead(gpu, step, edits);
        GD.Print($"channel-cost: {edits.Length} edits, {milliseconds:F2} ms at the start of the step ({where})");
    }

    // The time of the start of the step; the read waits for the GPU, so that no step pays for the one before.
    private static double BeginAndRead(GpuWaterSolver gpu, long step, ChannelEdit[] edits)
    {
        var watch = Stopwatch.StartNew();
        gpu.BeginStep(step, new WaterStepInput { ChannelEdits = edits }, 1);
        var milliseconds = watch.Elapsed.TotalMilliseconds;
        gpu.Advance(1);
        gpu.ReadChannelTable();

        return milliseconds;
    }

    private static ChannelEdit[] Ditches(int count) =>
    [
        .. Enumerable.Range(0, count).SelectMany(ditch => Enumerable.Range(0, 100)
            .Select(i => new ChannelEdit(new FaceIndex((StartOf(ditch) + i) * 2), Ditch))),
    ];

    // The south face of a cell of one ditch in twenty: the cell below gets a record, so the block moves.
    private static IEnumerable<FaceIndex> Beside(int along) =>
        Enumerable.Range(0, Edits).Select(i => new FaceIndex(((StartOf(i * 20) + along) * 2) + 1));

    // Ten ditches in a row of the map, 200 cells apart, every ten rows.
    private static int StartOf(int ditch) =>
        (((ditch / 10 * 10) + 3) * WideShape.WidthCells) + (ditch % 10 * 200) + 3;

    private static GpuWaterSolver NewWideGpu() => new(
        WideShape, Enumerable.Repeat(new Elevation(BedUnits), WideShape.CellCount).ToArray(),
        HarnessCases.Parameters);

    private static ChannelEdit RandomEdit(Random random)
    {
        var face = new FaceIndex(random.Next(64) * 67 % Shape.FaceCount);

        return random.Next(5) == 0
            ? ChannelEdit.Removal(face)
            : new ChannelEdit(face, new ChannelFace(
                (ushort)(random.Next(2) == 0 ? 50 : 100), random.Next(1_000, 30_000), (ushort)random.Next(1, 512),
                (ushort)(random.Next(4) == 0 ? 0 : 1_000), false));
    }

    private static WaterState TwoChannels()
    {
        var state = new WaterState(Shape);
        var (faces, bits, remainders) = TwoFlows();
        state.LoadChannelsFrom(faces, bits, remainders);

        return state;
    }

    private static ChannelEdit[] BothRows() => [new(First, Ditch), new(Second, Ditch)];

    private static void Step(IWaterSolver solver, long step, params ChannelEdit[] edits)
    {
        solver.BeginStep(step, new WaterStepInput { ChannelEdits = edits }, Substeps);
        solver.Advance(Substeps);
    }

    private static (FaceIndex Face, ChannelFace Channel)[] TableOf(CpuWaterSolver cpu) =>
    [
        .. Enumerable.Range(0, Shape.FaceCount).Select(face => new FaceIndex(face))
            .Select(face => (Face: face, Has: cpu.TryGetChannel(face, out var channel), Channel: channel))
            .Where(entry => entry.Has).Select(entry => (entry.Face, entry.Channel)),
    ];

    private static string? Difference(WaterState expected, WaterState actual)
    {
        var (left, right) = (ChannelPair.ChannelsOf(expected), ChannelPair.ChannelsOf(actual));

        return left.SequenceEqual(right)
            ? HarnessCases.Difference(expected, actual, "channels")
            : $"channel flows: {string.Join(' ', right.Take(4))} ({right.Length}), expected "
                + $"{string.Join(' ', left.Take(4))} ({left.Length})";
    }

    private static Elevation[] FlatBed() => Enumerable.Repeat(new Elevation(BedUnits), Shape.CellCount).ToArray();

    private static GpuWaterSolver NewGpu() => new(Shape, FlatBed(), HarnessCases.Parameters);

    private static CpuWaterSolver NewCpu() =>
        new(Shape, FlatBed(), HarnessCases.Parameters, new Simulation.Loop.PartitionRunner(1));
}
