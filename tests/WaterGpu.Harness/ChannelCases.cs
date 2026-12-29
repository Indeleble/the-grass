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
/// against the twin fed with the same inputs. The valley is dry and the core does not read the channels yet.
/// </summary>
internal static class ChannelCases
{
    private const int Substeps = 3;
    private const int Edits = 100;
    private const int BedUnits = 1_000;

    private static readonly GridShape Shape = new(64, 64, 16);
    private static readonly ChannelFace Ditch = new(50, 3_000, 200, 1_000, false);

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["new-solver-dry"] = NewSolverIsDry,
        ["channel-table"] = Table,
        ["channel-flows"] = FlowsThroughTheGpu,
        ["channel-flow-removed"] = () => FlowsAfter(ChannelEdit.Removal(First)),
        ["channel-flow-shut"] = () => FlowsAfter(new ChannelEdit(First, Ditch with { OpeningPermille = 0 })),
        ["channel-flow-first-input"] = FirstInputWithoutARow,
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

    // What is loaded comes back bit for bit, before the first step and after it has been through the buffers.
    private static string? FlowsThroughTheGpu()
    {
        using var gpu = NewGpu();
        var loaded = TwoChannels();
        gpu.Load(loaded);
        var before = Difference(loaded, gpu.ExportState());
        Step(gpu, 1, new(First, Ditch), new(Second, Ditch));

        return before ?? Difference(loaded, gpu.ExportState());
    }

    private static string? FlowsAfter(ChannelEdit edit)
    {
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        foreach (var solver in (IWaterSolver[])[cpu, gpu])
        {
            solver.Load(TwoChannels());
            Step(solver, 1, new(First, Ditch), new(Second, Ditch));
            Step(solver, 2, edit);
        }

        return Difference(cpu.ExportState(), gpu.ExportState());
    }

    private static string? FirstInputWithoutARow()
    {
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        foreach (var solver in (IWaterSolver[])[cpu, gpu])
        {
            solver.Load(TwoChannels());
            Step(solver, 1, new ChannelEdit(Second, Ditch));
            Step(solver, 2, new ChannelEdit(First, Ditch));
        }

        return Difference(cpu.ExportState(), gpu.ExportState());
    }

    // New cells before and after the ones with flow, in the same chunk and in enough others for the buffers to grow.
    private static string? FlowsAfterTheBlocksMove()
    {
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        var more = Enumerable.Range(0, 2_000).Select(i => new ChannelEdit(new FaceIndex((i * 4) + 4), Ditch))
            .Where(edit => edit.Face != Second).ToArray();
        foreach (var solver in (IWaterSolver[])[cpu, gpu])
        {
            solver.Load(TwoChannels());
            Step(solver, 1, new(First, Ditch), new(Second, Ditch));
            Step(solver, 2, [.. more.Take(20)]);
            Step(solver, 3, [.. more.Skip(20)]);
        }

        return Difference(cpu.ExportState(), gpu.ExportState());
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
        var expected = (Shape.ChunkCount * header) + (41 * record);
        GD.Print($"channel-bytes: {all} after a load, {one} for one edit, {none} without edits");

        return all != expected ? $"{all} bytes after a load; {expected} expected"
            : one is <= 0 or > header + (2 * record) ? $"{one} bytes for one edit in an empty chunk"
            : none != 0 ? $"{none} bytes without edits"
            : null;
    }

    // ADR-0020, criterion 5: a datum, never a condition.
    private static string? Cost()
    {
        using var gpu = NewGpu();
        var edits = Enumerable.Range(0, Edits).Select(i => new ChannelEdit(new FaceIndex(i * 80), Ditch)).ToArray();
        Step(gpu, 1);
        var watch = Stopwatch.StartNew();
        gpu.BeginStep(2, new WaterStepInput { ChannelEdits = edits }, Substeps);
        var milliseconds = watch.Elapsed.TotalMilliseconds;
        gpu.Advance(Substeps);
        gpu.ReadChannelTable();
        GD.Print($"channel-cost: {Edits} edits, {milliseconds:F2} ms at the start of the step");

        return null;
    }

    // CA-46, as data: ditches of 100 faces in a row, spread over a map of 4 km.
    private static string? Memory()
    {
        var shape = new GridShape(2_048, 2_048, 16);
        var bed = Enumerable.Repeat(new Elevation(BedUnits), shape.CellCount).ToArray();
        foreach (var ditches in (int[])[0, 200, 2_000])
        {
            using var gpu = new GpuWaterSolver(shape, bed, HarnessCases.Parameters);
            var edits = Enumerable.Range(0, ditches).SelectMany(ditch =>
            {
                var cell = ((ditch / 10 * 10) + 3) * shape.WidthCells + (ditch % 10 * 200) + 3;
                return Enumerable.Range(0, 100).Select(i => new ChannelEdit(new FaceIndex((cell + i) * 2), Ditch));
            }).ToArray();
            gpu.Load(new WaterState(shape));
            var watch = Stopwatch.StartNew();
            gpu.BeginStep(1, new WaterStepInput { ChannelEdits = edits }, 1);
            GD.Print($"channel-memory: {ditches} ditches, {gpu.ChannelBytesAllocated / 1e6:F2} MB, first step after a "
                + $"load {watch.Elapsed.TotalMilliseconds:F0} ms");
        }

        return null;
    }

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
        state.LoadChannelsFrom([First.Value, Second.Value], [0x3F80_0000, 0xBF00_0000], [1_234, -5_678]);

        return state;
    }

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
        var (left, right) = (Flows(expected), Flows(actual));

        return left.SequenceEqual(right)
            ? HarnessCases.Difference(expected, actual, "channels")
            : $"channel flows: {string.Join(' ', right.Take(4))} ({right.Length}), expected "
                + $"{string.Join(' ', left.Take(4))} ({left.Length})";
    }

    private static (int Face, uint Flow, int Remainder)[] Flows(WaterState state)
    {
        var faces = new int[state.ChannelCount];
        var bits = new uint[state.ChannelCount];
        var remainders = new int[state.ChannelCount];
        state.CopyChannelsTo(faces, bits, remainders);

        return [.. Enumerable.Range(0, faces.Length).Select(i => (faces[i], bits[i], remainders[i]))];
    }

    private static Elevation[] FlatBed() => Enumerable.Repeat(new Elevation(BedUnits), Shape.CellCount).ToArray();

    private static GpuWaterSolver NewGpu() => new(Shape, FlatBed(), HarnessCases.Parameters);

    private static CpuWaterSolver NewCpu() =>
        new(Shape, FlatBed(), HarnessCases.Parameters, new Simulation.Loop.PartitionRunner(1));
}
