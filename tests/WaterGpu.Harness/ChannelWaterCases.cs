using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The water along the ditches on the GPU against the twin (obras hidráulicas 012; ADR-0020 D9). The dynamics may
/// differ within a tolerance; the balance of the GPU is exact to the unit.
/// </summary>
internal static class ChannelWaterCases
{
    private const double HydrographIoU = 0.997;

    // One step from the same state, which is where a formula that differs would show: 2 units and 5e-4 m²/s of a
    // channel flow of up to 6e-2. Over hundreds of steps the gap in a cell is only written down: the sheet over a
    // ditch sloshes, and the twin against itself with one unit added drifts as far (measured 2026-12-29: 154 units on
    // the river, 435 on the tank).
    private const int StepUnits = 2;
    private const double StepFlow = 5e-4;

    private const int StepsBetweenChecks = 50;
    private const int TwinPartitions = 8;
    private const int Film = 80;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["channel-water-tank"] = () => Parity(ChannelWaterMaps.Pit(), "tank"),
        ["channel-water-dry-tank"] = () => Parity(ChannelWaterMaps.Pit(100, depth: 0), "empty tank", reaches: false),
        ["channel-water-straight0"] = () => Parity(ChannelWaterMaps.Stroke("straight0", 600), "straight 0°"),
        ["channel-water-straight45"] = () => Parity(ChannelWaterMaps.Stroke("straight45", 600), "straight 45°"),
        ["channel-water-arcs5"] = () => Parity(ChannelWaterMaps.Stroke("arcs5", 600), "arcs of 5 m"),
        ["channel-water-river"] = () => Parity(ChannelWaterMaps.River(400), "river"),
        ["channel-water-shut"] = ShutHalfWay,
        ["channel-water-film-below"] = () => ThinSheet(-1),
        ["channel-water-film-above"] = () => ThinSheet(1),
        ["channel-water-wakes"] = WakesAStillChunk,
        ["channel-water-grow"] = BuffersThatGrow,
        ["channel-water-moved"] = RecordsThatMove,
        ["channel-water-repeat"] = Repeat,
        ["channel-core-cost"] = CoreCost,
        ["channel-core-cost-dense"] = CoreCostDense,
    };

    private static string? Parity(DitchMap map, string label, bool reaches = true)
    {
        using var pair = new Pair(map.Valley);
        for (var step = 1; step <= map.Steps; step++)
        {
            pair.Step(map.StepInput(step), map.Substeps);
            if (step % StepsBetweenChecks != 0 && step != 1)
            {
                continue;
            }

            if ((pair.Compare($"{label}, step {step}") ?? pair.OneStep(map, step, $"{label}, after step {step}")) is
                { } failure)
            {
                return failure;
            }
        }

        pair.Report(label);
        var far = pair.Gpu.ExportState().WaterAt(map.Far);

        return !reaches || far > 0 ? pair.Compare(label) : $"{label}: no water at the far end of the ditch";
    }

    // A gate shut in the middle of a chain with water in it: nothing more goes along that face.
    private static string? ShutHalfWay()
    {
        var map = ChannelWaterMaps.Pit(100);
        using var pair = new Pair(map.Valley);
        var shut = map.Channels[map.Channels.Length / 2];
        for (var step = 1; step <= map.Steps; step++)
        {
            var input = step == 40
                ? new WaterStepInput
                {
                    ChannelEdits = [new ChannelEdit(shut.Face, shut.Channel!.Value with { OpeningPermille = 0 })],
                }
                : map.StepInput(step);
            pair.Step(input, map.Substeps);
            if (step % 10 == 0 && pair.Compare($"shut gate, step {step}") is { } failure)
            {
                return failure;
            }
        }

        return null;
    }

    // The film of a ditched cell is that of its ditch: the same sheet over the whole cell would not move.
    private static string? ThinSheet(int fromTheFilm)
    {
        var parameters = CoreValley.TwinParameters with
        {
            ActivationPeriodSubsteps = 4,
            MinFlowDepthMetres = new(2, 1_000),
        };
        var water = (Film / 4) + fromTheFilm;
        var valley = ChannelWaterMaps.Valley(
            new GridShape(8, 8, 4), (_, _) => 10.1,
            (x, z) => x == 2 && z == 2 ? water / (double)CoreValley.UnitsPerMetre : 0, parameters);
        using var pair = new Pair(valley);
        var edit = ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, 2, 2), 9.7);
        for (var step = 1; step <= 20; step++)
        {
            pair.Step(step == 1 ? new WaterStepInput { ChannelEdits = [edit] } : new WaterStepInput(), 8);
        }

        var moved = pair.Gpu.ExportState().WaterAt(valley.Cell(3, 2)) > 0;

        return moved != fromTheFilm > 0
            ? $"{water} units in a ditch: water {(moved ? "moved" : "did not move")}"
            : pair.Compare("thin sheet");
    }

    // A chunk that has gone still is not looked at again on its own: the new channel has to wake it.
    private static string? WakesAStillChunk()
    {
        const int water = 60;
        var parameters = CoreValley.TwinParameters with
        {
            ActivationPeriodSubsteps = 4,
            MinFlowDepthMetres = new(2, 1_000),
        };
        var valley = ChannelWaterMaps.Valley(
            new GridShape(16, 16, 4), (_, _) => 10.1,
            (x, z) => x == 2 && z == 2 ? water / (double)CoreValley.UnitsPerMetre : 0, parameters);
        using var pair = new Pair(valley);
        for (var step = 1; step <= 3; step++)
        {
            pair.Step(new WaterStepInput(), 8);
        }

        var edit = ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, 2, 2), 9.7);
        pair.Step(new WaterStepInput { ChannelEdits = [edit] }, 8);
        if (pair.Gpu.ExportState().WaterAt(valley.Cell(3, 2)) == 0)
        {
            return "a channel dug in a still chunk lets nothing out";
        }

        return pair.Compare("woken chunk");
    }

    // New ditches, enough for the buffers to grow, while water runs along the first one.
    private static string? BuffersThatGrow()
    {
        var map = ChannelWaterMaps.Pit();
        using var pair = new Pair(map.Valley);
        for (var step = 1; step <= 20; step++)
        {
            pair.Step(map.StepInput(step), map.Substeps);
        }

        var before = pair.Gpu.ChannelBytesAllocated;
        var more = Enumerable.Range(21, 10)
            .SelectMany(z => Enumerable.Range(0, 30)
                .Select(x => ChannelWaterMaps.Channel(map.Valley, ChannelWaterMaps.East(map.Valley, x, z), 9.8)));
        pair.Step(new WaterStepInput { ChannelEdits = ChannelWaterMaps.Sorted(more) }, map.Substeps);
        if (pair.Gpu.ChannelBytesAllocated <= before)
        {
            return "the buffers did not grow: the case proves nothing";
        }

        var failure = pair.Compare("the step with the new ditches");
        for (var step = 22; step <= 30; step++)
        {
            pair.Step(new WaterStepInput(), map.Substeps);
        }

        return failure ?? pair.Compare("after the buffers grew");
    }

    // More ditches in the chunks of the first one, and then without them: its records move to another block each time,
    // and what they leave behind must not move water again. One gate of the chain shuts on the way.
    private static string? RecordsThatMove()
    {
        var map = ChannelWaterMaps.Pit();
        using var pair = new Pair(map.Valley);
        var more = Enumerable.Range(12, 3)
            .SelectMany(z => Enumerable.Range(20, 11).Select(x => ChannelWaterMaps.East(map.Valley, x, z)))
            .ToArray();
        var shut = map.Channels[^2];
        for (var step = 1; step <= 40; step++)
        {
            pair.Step(step switch
            {
                10 => new WaterStepInput
                {
                    ChannelEdits = ChannelWaterMaps.Sorted(
                        more.Select(face => ChannelWaterMaps.Channel(map.Valley, face, 9.8))
                            .Append(new ChannelEdit(shut.Face, shut.Channel!.Value with { OpeningPermille = 0 }))),
                },
                20 => new WaterStepInput
                {
                    ChannelEdits = ChannelWaterMaps.Sorted(more.Select(ChannelEdit.Removal)),
                },
                _ => map.StepInput(step),
            }, map.Substeps);
            if (step % 10 is 0 or 1 && pair.Compare($"moved records, step {step}") is { } failure)
            {
                return failure;
            }
        }

        return null;
    }

    // Two runs of the same case on the GPU, one of them with every step in pieces (ADR-0020, criterion 8).
    private static string? Repeat()
    {
        var map = ChannelWaterMaps.River(200);
        var whole = Run(map, map.Substeps);
        var again = Run(map, map.Substeps);
        var pieces = Run(map, 3);

        return SameState(whole, again, "a second run") ?? SameState(whole, pieces, "the steps in pieces");
    }

    private static WaterState Run(DitchMap map, int piece)
    {
        using var gpu = map.Valley.NewGpu();
        gpu.Load(map.Valley.Start);
        for (var step = 1; step <= map.Steps; step++)
        {
            gpu.BeginStep(step, map.StepInput(step), map.Substeps);
            while (gpu.Advance(piece) > 0)
            {
            }
        }

        return gpu.ExportState();
    }

    private static string? SameState(WaterState expected, WaterState actual, string what)
    {
        var (left, right) = (ChannelsOf(expected), ChannelsOf(actual));

        return left.SequenceEqual(right)
            ? HarnessCases.Difference(expected, actual, what)
            : $"{what}: other channel flows";
    }

    private static (int Face, uint Flow, int Remainder)[] ChannelsOf(WaterState state)
    {
        var faces = new int[state.ChannelCount];
        var bits = new uint[state.ChannelCount];
        var remainders = new int[state.ChannelCount];
        state.CopyChannelsTo(faces, bits, remainders);

        return [.. Enumerable.Range(0, faces.Length).Select(i => (faces[i], bits[i], remainders[i]))];
    }

    // ADR-0020, criterion 1, and CA-46: the loads of spike S-7d. A datum, never a condition: it is compared with
    // another build at the same place of the series, and the first run only warms the GPU up.
    private static string? CoreCost()
    {
        foreach (var load in (string[])["none", "none", "200", "200-grouped", "2000", "none", "200", "200-grouped", "2000"])
        {
            Measure($"S-7d {load}", ChannelWaterMaps.SpikeLoad(load switch
            {
                "none" => 0,
                "2000" => 2_000,
                _ => 200,
            }, load == "200-grouped"));
        }

        return null;
    }

    // A comb of ditches. On even ground the map without ditches costs little more than half: the core waits for the
    // memory, and what repeats along the map seems to travel compressed; so only uneven ground compares like with
    // like (measured 2026-12-29).
    private static string? CoreCostDense()
    {
        foreach (var uneven in (bool[])[true, false])
        {
            foreach (var ditches in (int[])[0, 0, 2_000, 0, 2_000])
            {
                Measure(
                    $"dense {(uneven ? "uneven" : "even")} {ditches}", ChannelWaterMaps.DenseLoad(ditches, uneven));
            }
        }

        return null;
    }

    private static void Measure(string label, (CoreValley Valley, ChannelEdit[] Channels) load)
    {
        const int substeps = 20;
        const int warmUp = 3;
        const int measured = 30;
        using var gpu = load.Valley.NewGpu();
        gpu.Load(load.Valley.Start);
        var times = new List<double>();
        for (var step = 1; step <= warmUp + measured; step++)
        {
            gpu.BeginStep(
                step, step == 1 ? new WaterStepInput { ChannelEdits = load.Channels } : new WaterStepInput(), substeps);
            gpu.ReadOutflow();
            var watch = Stopwatch.StartNew();
            gpu.Advance(substeps);
            gpu.ReadOutflow();
            if (step > warmUp)
            {
                times.Add(watch.Elapsed.TotalMilliseconds / substeps);
            }
        }

        times.Sort();
        GD.Print($"channel-core-cost: {label}, {times[times.Count / 2]:F3} ms per substep (median of {measured} steps "
            + $"of {substeps}; least {times[0]:F3}); {ChannelWaterMaps.MarkedChunks(load.Valley, load.Channels)} of "
            + $"{load.Valley.Shape.ChunkCount} chunks marked");

        // Waits for the GPU: a read still in flight when the engine quits crashes it (TD-514).
        gpu.ExportState();
    }

    // Both solvers on the same valley, and the balance of the GPU step by step.
    private sealed class Pair : IDisposable
    {
        private readonly CoreValley _valley;
        private readonly CpuWaterSolver _cpu;
        private long _total;
        private long _step;
        private int _largestCellGap;
        private double _largestFlowGap;
        private int _largestStepGap;
        private double _largestStepFlowGap;
        private double _lowestIoU = 1;
        private int _otherRemainders;

        public Pair(CoreValley valley)
        {
            _valley = valley;
            _cpu = valley.NewCpu(TwinPartitions);
            Gpu = valley.NewGpu();
            _cpu.Load(valley.Start);
            Gpu.Load(valley.Start);
            _total = CoreValley.Total(valley.Start);
        }

        public GpuWaterSolver Gpu { get; }

        public void Step(WaterStepInput input, int substeps)
        {
            _step++;
            _cpu.BeginStep(_step, input, substeps);
            _cpu.Advance(substeps);
            _cpu.WaitSummary(_step);
            Gpu.BeginStep(_step, input, substeps);
            Gpu.Advance(substeps);
            _total += _valley.Arrived(input) - Gpu.ReadOutflow();
        }

        public string? Compare(string label)
        {
            var twin = _cpu.ExportState();
            var gpu = Gpu.ExportState();
            var water = CoreValley.Water(gpu);
            if (water.Any(units => units < 0))
            {
                return $"{label}: negative water on the GPU";
            }

            if (CoreValley.Total(gpu) != _total)
            {
                return $"{label}: {CoreValley.Total(gpu)} units on the GPU; {_total} expected";
            }

            var gap = CellGap(twin, gpu);
            var flow = FlowGapOf(twin, gpu);
            var iou = CoreValley.WetIoU(twin, gpu, CoreValley.WetUnits);
            _largestCellGap = Math.Max(_largestCellGap, gap);
            _largestFlowGap = Math.Max(_largestFlowGap, flow ?? 0);
            _lowestIoU = Math.Min(_lowestIoU, iou);
            _otherRemainders = ChannelsOf(twin).Zip(ChannelsOf(gpu)).Count(p => p.First.Remainder != p.Second.Remainder);
            if (iou < HydrographIoU || flow is null)
            {
                return $"{label}: IoU {iou:F5}, {gap} units apart in a cell, "
                    + (flow is null ? "other faces with channel" : "the same faces with channel");
            }

            return Chunks(label);
        }

        // Both solvers loaded with the state of the twin and fed the next step, with every channel again.
        public string? OneStep(DitchMap map, long step, string label)
        {
            var state = _cpu.ExportState();
            var input = map.InputOf(step + 1) with { ChannelEdits = map.Channels };
            using var cpu = _valley.NewCpu(TwinPartitions);
            using var gpu = _valley.NewGpu();
            foreach (var solver in (ReadOnlySpan<IWaterSolver>)[cpu, gpu])
            {
                solver.Load(state);
                solver.BeginStep(1, input, map.Substeps);
                solver.Advance(map.Substeps);
            }

            var (twin, other) = (cpu.ExportState(), gpu.ExportState());
            var gap = CellGap(twin, other);
            var flow = FlowGapOf(twin, other);
            _largestStepGap = Math.Max(_largestStepGap, gap);
            _largestStepFlowGap = Math.Max(_largestStepFlowGap, flow ?? 0);

            return gap <= StepUnits && flow <= StepFlow
                ? null
                : $"{label}: one step leaves {gap} units apart in a cell and a channel flow {flow:E2} m²/s apart";
        }

        private static int CellGap(WaterState twin, WaterState gpu) =>
            CoreValley.Water(gpu).Zip(CoreValley.Water(twin), (a, b) => Math.Abs(a - b)).Max();

        // Null if they do not have the same faces with channel.
        private static double? FlowGapOf(WaterState twin, WaterState gpu)
        {
            var (left, right) = (ChannelsOf(twin), ChannelsOf(gpu));
            if (!left.Select(channel => channel.Face).SequenceEqual(right.Select(channel => channel.Face)))
            {
                return null;
            }

            return left.Length == 0 ? 0 : left.Zip(right).Max(p => Math.Abs(
                BitConverter.UInt32BitsToSingle(p.First.Flow) - BitConverter.UInt32BitsToSingle(p.Second.Flow)));
        }

        public void Report(string label) => GD.Print(
            $"{label}: lowest IoU above 5 cm {_lowestIoU:F5}, largest gap in a cell {_largestCellGap} units, largest "
            + $"gap of a channel flow {_largestFlowGap:E2} m²/s, {_otherRemainders} channel remainders other than the "
            + $"twin's at the last check; one step from the same state: {_largestStepGap} units, "
            + $"{_largestStepFlowGap:E2} m²/s");

        public void Dispose()
        {
            _cpu.Dispose();
            Gpu.Dispose();
        }

        private string? Chunks(string label)
        {
            var (twin, gpu) = (_cpu.ActiveChunkList(), Gpu.ActiveChunkList());

            return twin.SequenceEqual(gpu)
                ? null
                : $"{label}: {gpu.Length} active chunks on the GPU, {twin.Length} in the twin";
        }
    }
}
