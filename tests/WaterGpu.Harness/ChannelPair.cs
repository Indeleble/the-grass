using System;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu.Harness;

/// <summary>Both solvers on the same valley, and the balance of the GPU step by step (obras hidráulicas 012).</summary>
internal sealed class ChannelPair : IDisposable
{
    private const double HydrographIoU = 0.997;

    // One step from the same state, which is where a formula that differs would show: 2 units and 5e-4 m²/s of a
    // channel flow of up to 6e-2. Over hundreds of steps the gap in a cell is only written down: the sheet over a
    // ditch sloshes, and the twin against itself with one unit added drifts as far (measured 2026-12-29: 154 units on
    // the river, 435 on the tank).
    private const int StepUnits = 2;
    private const double StepFlow = 5e-4;

    // A run of up to some 50 steps does not have the time to drift: 5 units and 7.5e-4 m²/s (measured 2026-12-29).
    private const int ShortUnits = 10;
    private const double ShortFlow = 1.5e-3;

    private const int TwinPartitions = 8;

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

    public ChannelPair(CoreValley valley)
    {
        _valley = valley;
        _cpu = valley.NewCpu(TwinPartitions);
        Gpu = valley.NewGpu();
        _cpu.Load(valley.Start);
        Gpu.Load(valley.Start);
        _total = CoreValley.Total(valley.Start);
    }

    public GpuWaterSolver Gpu { get; }

    /// <summary>A run short enough for the gap between the solvers to be a fault and not their drift.</summary>
    public bool IsShort { get; init; }

    /// <summary>The water from which a cell counts for the extent; below 5 cm where no cell gets that deep.</summary>
    public int WetUnits { get; init; } = CoreValley.WetUnits;

    public WaterState Twin => _cpu.ExportState();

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
        var iou = CoreValley.WetIoU(twin, gpu, WetUnits);
        _largestCellGap = Math.Max(_largestCellGap, gap);
        _largestFlowGap = Math.Max(_largestFlowGap, flow ?? 0);
        _lowestIoU = Math.Min(_lowestIoU, iou);
        _otherRemainders = ChannelsOf(twin).Zip(ChannelsOf(gpu)).Count(p => p.First.Remainder != p.Second.Remainder);
        if (iou < HydrographIoU || flow is null)
        {
            return $"{label}: IoU {iou:F5}, {gap} units apart in a cell, "
                + (flow is null ? "other faces with channel" : "the same faces with channel");
        }

        if (IsShort && (gap > ShortUnits || flow > ShortFlow))
        {
            return $"{label}: {gap} units apart in a cell, {flow:E2} m²/s apart in a channel";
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

    /// <summary>The channels of a state in face order, the flow by its bits.</summary>
    public static (int Face, uint Flow, int Remainder)[] ChannelsOf(WaterState state)
    {
        var faces = new int[state.ChannelCount];
        var bits = new uint[state.ChannelCount];
        var remainders = new int[state.ChannelCount];
        state.CopyChannelsTo(faces, bits, remainders);

        return [.. Enumerable.Range(0, faces.Length).Select(i => (faces[i], bits[i], remainders[i]))];
    }

    public static int CellGap(WaterState twin, WaterState gpu) =>
        CoreValley.Water(gpu).Zip(CoreValley.Water(twin), (a, b) => Math.Abs(a - b)).Max();

    // Null if they do not have the same faces with channel.
    public static double? FlowGapOf(WaterState twin, WaterState gpu)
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
        $"{label}: lowest IoU above {WetUnits} units {_lowestIoU:F5}, largest gap in a cell {_largestCellGap} units, largest "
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
