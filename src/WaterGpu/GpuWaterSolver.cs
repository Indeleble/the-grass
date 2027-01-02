using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

[assembly: InternalsVisibleTo("WaterGpu.Harness")]

namespace TheGrass.WaterGpu;

/// <summary>What the sources of a step served, and the cell sums of its inputs that overflowed int32.</summary>
internal sealed record GpuServedWater(int[] Withdrawals, int[] Transfers, uint Overflows);

/// <summary>What the GPU solver refuses before anything changes.</summary>
internal static class GpuWaterLimits
{
    // The one climate region of the valley (StormRain.ValleyRegion of the twin, which is internal to Simulation).
    private const int ValleyRegion = 0;

    public static void ThrowIfUnsupported(WaterStepInput input)
    {
        if (input.Rain.Any(rain => rain.Region != ValleyRegion))
        {
            throw new NotSupportedException("The GPU only takes the rain of the one climate region of the valley.");
        }

        // Ignoring its soil work would lose water too: it would neither enter the map nor be missed (hydrology 039c
        // brings it).
        if (HasSoilWork(input))
        {
            throw new NotSupportedException("The GPU solver has no soil moisture yet: use the twin for a map with it.");
        }
    }

    // Water crosses at most one face per substep: within a period no longer than a chunk it cannot leave the
    // chunks around the ones that held it. The same check and error as the twin (rule 6 of the activation).
    public static void ThrowIfWaterCouldOutrunTheActiveChunks(GridShape shape, WaterSolverParameters parameters)
    {
        var period = parameters.ActivationPeriodSubsteps;
        if (period < 1 || period > shape.ChunkSideCells)
        {
            throw new ArgumentException(
                $"An activation period of {period} substeps does not fit chunks of {shape.ChunkSideCells} cells.",
                nameof(parameters));
        }
    }

    private static bool HasSoilWork(WaterStepInput input) =>
        input.SoilGround is not null || input.SoilSubstep is not null || input.Storm is not null
        || input.SoilAdditions.Count > 0 || input.PercolationFactorsQ16.Count > 0;
}

/// <summary>
/// The water solver on the main rendering device of Godot (ADR-0001 D2 and D13). It holds the working copy only:
/// no rules, no parameters of its own, no decisions. The state it exports is the state it was loaded with
/// (ADR-0012, «Determinismo»). A step runs as in the twin: the edits and the sources once, then the substeps,
/// each with the activation of its chunks, the faces, the movements and the outlets.
/// </summary>
public sealed class GpuWaterSolver : ISplitWaterSolver
{
    private readonly GridShape _shape;
    private readonly GpuWaterBed _bed;
    private readonly GpuWaterBuffers _buffers;
    private readonly GpuWaterChannels _channels;
    private readonly GpuWaterSources _sources;
    private readonly GpuWaterCore _core;
    private readonly GpuWaterSummary _summary;
    private readonly GpuWaterReadback _summaryReads;
    private readonly GpuWaterSheetReads _sheet;
    private readonly GpuWaterSurface? _surface;

    private long _step;
    private int _substeps;
    private int _pendingSubsteps;
    private long _riverInflow;
    private bool _disposed;

    // Why the solver is invalid until the next Load (D42, hydrology 041 and 054), or null.
    private string? _failure;

    /// <param name="bed">The effective bed of every cell: terrain plus obstacle.</param>
    /// <param name="parameters">Those of data/: the coefficients of each step come from them.</param>
    /// <exception cref="NotSupportedException">A device without compute.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A bed beyond the 32 bits of the GPU.</exception>
    /// <exception cref="ArgumentException">An activation period longer than the side of a chunk, as the twin.
    /// </exception>
    public GpuWaterSolver(GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(bed);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNotEqual(bed.Count, shape.CellCount, nameof(bed));
        GpuWaterLimits.ThrowIfWaterCouldOutrunTheActiveChunks(shape, parameters);

        _shape = shape;
        _bed = new GpuWaterBed(bed);
        var device = MainDevice();
        _buffers = new GpuWaterBuffers(device, shape, _bed.Units);
        _summaryReads = new GpuWaterReadback(device);
        _sheet = new GpuWaterSheetReads(device, _buffers, shape.CellCount);
        try
        {
            _channels = new GpuWaterChannels(device, shape, bed);
            _sources = new GpuWaterSources(device, shape.CellCount);
            _core = new GpuWaterCore(device, _buffers, _channels, shape, parameters);
            _summary = new GpuWaterSummary(device, _buffers, _channels, shape);
            _surface = GpuWaterSurface.IsSupported(device)
                ? new GpuWaterSurface(device, _buffers, _channels, shape)
                : null;
        }
        catch
        {
            _summary?.Dispose();
            _core?.Dispose();
            _sources?.Dispose();
            _channels?.Dispose();
            _buffers.Dispose();
            throw;
        }
    }

    /// <summary>A seam for the harness: every chunk is computed, the reference of the activation.</summary>
    internal bool ComputeEveryChunk { get; init; }

    /// <summary>A seam for the harness: runs once the sources of a step have been dispatched.</summary>
    internal Action? AfterSources { get; init; }

    /// <summary>A seam for the harness: runs before the pending edits of the bed are uploaded.</summary>
    internal Action? BeforeBedUpload { get; init; }

    /// <summary>For the harness only: uploads the buffers without the checks of a <see cref="WaterState"/>, so
    /// that a NaN or a negative water reaches the GPU.</summary>
    internal void LoadUnchecked(int[] water, uint[] flowBits, int[] remainders)
    {
        _buffers.Upload(water, flowBits, remainders);
        _channels.Load(new WaterState(_shape));
        StartOver();
    }

    /// <summary>For the harness only: the summary of the loaded state as if <paramref name="step"/> had just ended,
    /// as the core caps every flow and a loaded NaN would not outlive a step.</summary>
    internal void SummarizeLoaded(long step)
    {
        _step = step;
        FinishStep();
    }

    /// <summary>For the harness only: a flow not finite in a channel, between two steps.</summary>
    internal void SpoilChannelFlow(FaceIndex face, float flow) => _channels.SpoilFlow(face, flow, _buffers.Current);

    /// <exception cref="ArgumentException">A state of another grid, or a cell whose bed × 4 + water does not fit
    /// 32 bits (the twin, with long, has no such limit). Nothing changes on the GPU.</exception>
    /// <exception cref="InvalidOperationException">The step under way still has substeps to run and the solver is
    /// valid, as the twin. Nothing changes on the GPU.</exception>
    public void Load(WaterState state)
    {
        if (_failure is null)
        {
            ThrowIfMidStep();
        }

        Replace(state, []);
    }

    void ISplitWaterSolver.LoadDropping(WaterState state, IReadOnlyList<BedElevationEdit> edits) =>
        Replace(state, edits);

    void ISplitWaterSolver.ThrowIfRejected(WaterStepInput input) => ThrowIfRejected(input);

    private void Replace(WaterState state, IReadOnlyList<BedElevationEdit> edits)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Shape != _shape)
        {
            throw new ArgumentException("The state is of another grid.", nameof(state));
        }

        var water = new int[_shape.CellCount];
        var flowBits = new uint[_shape.FaceCount];
        var remainders = new int[_shape.FaceCount];
        state.CopyTo(water, flowBits, remainders);
        _bed.ChangeUnder(water, GpuWaterBed.UnitsOf(edits));

        // From here a failure leaves part of each state on the GPU (TD-488); the end of the load clears this.
        _failure = "A load failed half way. Load a state to go on.";
        if (edits.Count > 0)
        {
            // The channels keep a bed of their own. Without their ditches first: the ground beside one could rise
            // beyond what its record holds.
            _channels.Load(state);
            _channels.Apply(new WaterStepInput { ElevationEdits = edits }, _buffers.Current);
        }

        _buffers.Upload(water, flowBits, remainders);
        _channels.Load(state);
        StartOver();
    }

    /// <summary>
    /// Applies the edits of the bed and the sources of the step on the GPU, before any substep, as the twin does at
    /// its first: every extraction, then the arrivals, then the rain. A rejected input changes nothing; a failure
    /// after that leaves the solver invalid until the next load, which keeps the edited bed.
    /// </summary>
    /// <exception cref="InvalidOperationException">The step before still has substeps to run, or the solver is
    /// invalid.</exception>
    /// <exception cref="NotSupportedException">The rain of a region other than the valley's, as in the twin, a
    /// conduit or a half-open gate, or any work of the soil.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map, or an edited bed beyond the
    /// 32 bits of the GPU.</exception>
    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        ThrowIfFailed();
        ThrowIfMidStep();
        StartOnTheGpu(worldStep, input, substeps, ThrowIfRejected(input));
        _step = worldStep;
        _sheet.StepBegun(worldStep);
        _substeps = _pendingSubsteps = substeps;
        _riverInflow = input.RiverInflows.Sum(inflow => (long)inflow.Units);
    }

    /// <summary>The step that ends here asks for its summary, and for its sheet if it was asked for.</summary>
    public int Advance(int maxSubsteps)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSubsteps);
        ThrowIfFailed();

        try
        {
            return Run(maxSubsteps);
        }
        catch (Exception failure)
        {
            // Half a step is no state at all (hydrology 041).
            _failure = $"Step {_step} failed half way: {failure.Message} Load a state to go on.";
            throw;
        }
    }

    /// <exception cref="InvalidOperationException">The summary says the state is invalid (D42): so is the solver,
    /// until the next Load.</exception>
    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
    {
        ThrowIfFailed();
        summary = _summaryReads.TryTake(worldStep, out var bytes) ? Valid(worldStep, bytes) : null!;

        return summary is not null;
    }

    /// <exception cref="InvalidOperationException">The step has not finished, or its state is invalid.</exception>
    public WaterChunkSummary WaitSummary(long worldStep)
    {
        ThrowIfFailed();

        return _summaryReads.Holds(worldStep)
            ? Valid(worldStep, _summaryReads.Wait(worldStep))
            : throw new InvalidOperationException($"Step {worldStep} has not finished.");
    }

    /// <summary>As the twin: the sheet of a step that has ended is copied now; otherwise when it ends.</summary>
    public void RequestSheet(long worldStep)
    {
        ThrowIfFailed();
        _sheet.Request(worldStep, _pendingSubsteps == 0 ? _sheet.BegunStep : null);
    }

    public bool TryTakeSheet(out WaterSheet sheet)
    {
        ThrowIfFailed();

        return _sheet.TryTake(out sheet);
    }

    public WaterSheet WaitSheet(long worldStep)
    {
        ThrowIfFailed();

        return _sheet.Wait(worldStep);
    }

    /// <summary>Blocking: one read per buffer, after every summary in flight, so that no invalid state is saved.
    /// </summary>
    /// <exception cref="InvalidOperationException">The step still has substeps to run, or the state is invalid.
    /// </exception>
    public WaterState ExportState()
    {
        ThrowIfFailed();
        ThrowIfMidStep();
        ThrowIfAnyStepInvalid();

        var water = new int[_shape.CellCount];
        var flowBits = new uint[_shape.FaceCount];
        var remainders = new int[_shape.FaceCount];
        _buffers.Download(water, flowBits, remainders);

        var state = new WaterState(_shape);
        state.LoadFrom(water, flowBits, remainders);
        _channels.ExportInto(state, _buffers.Current);

        return state;
    }

    /// <summary>
    /// Blocking, for the harness only: what the sources of the step served, in the order of the input, and how
    /// many cell sums overflowed int32.
    /// </summary>
    internal GpuServedWater ReadServed() => _sources.ReadServed();

    /// <summary>Blocking, for the harness only: the units that left through the outlets in the last step.</summary>
    internal long ReadOutflow() => _core.ReadOutflow();

    /// <summary>Blocking, for the harness only: the chunks the last activation pass chose, ascending.</summary>
    internal int[] ActiveChunkList() => _buffers.ActiveChunks();

    /// <summary>For the harness only: the carry of the core on each movement, remainder and donor cap. It
    /// overwrites the state: load another before stepping.</summary>
    internal (int[] Units, int[] Remainders) ProbeCarry(float[] movements, int[] remainders, int[] caps)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(movements.Length, _shape.FaceCount, nameof(movements));

        return _core.ProbeCarry(movements, remainders, caps);
    }

    /// <summary>Blocking, for the harness only: the channel table as the buffers of the GPU hold it.</summary>
    internal IReadOnlyList<(FaceIndex Face, ChannelFace Channel)> ReadChannelTable() => _channels.ReadTable();

    /// <summary>For the harness only: the bytes of headers and records the last step uploaded.</summary>
    internal long ChannelBytesUploaded => _channels.BytesUploaded;

    /// <summary>For the harness only: the bytes the channel buffers take on the GPU.</summary>
    internal long ChannelBytesAllocated => _channels.BytesAllocated;

    /// <summary>The surface the render reads (render 024); null once released or on a device without its format.
    /// </summary>
    internal GpuWaterSurface? Surface => _disposed ? null : _surface;

    /// <summary>Blocking, for the harness only: the water of the current copy, also half way through a step.
    /// </summary>
    internal int[] ReadWater()
    {
        var water = new int[_shape.CellCount];
        _buffers.Download(water, new uint[_shape.FaceCount], new int[_shape.FaceCount]);

        return water;
    }

    /// <summary>Blocking, for the harness only: the bed on the GPU, which the render reads.</summary>
    internal int[] ReadBed()
    {
        var bed = new int[_shape.CellCount];
        _buffers.DownloadBed(bed);

        return bed;
    }

    /// <summary>Its asynchronous reads whose callback has not come yet, also once released (TD-514).</summary>
    internal int ReadsOwed => _summaryReads.Owed + _sheet.Owed;

    // The surface, the core and the sources first: their uniform sets hold the buffers of the state. A second call does
    // nothing, so that freeing a RID twice writes no error.
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _surface?.Dispose();
        _summary.Dispose();
        _summaryReads.Dispose();
        _sheet.Dispose();
        _core.Dispose();
        _sources.Dispose();
        _channels.Dispose();
        _buffers.Dispose();
    }

    // Every cell before anything changes, as the twin. Arrivals that overflow a cell are only flagged later, by the
    // summary of the step (sources-overflow). It reads nothing that changes, so any thread may ask. Returns the edits
    // of the bed in the units of the GPU.
    private (int Cell, int Units)[] ThrowIfRejected(WaterStepInput input)
    {
        GpuWaterLimits.ThrowIfUnsupported(input);
        _channels.ThrowIfUnsupported(input.ChannelEdits);
        WaterSources.ThrowIfBeyondTheMap(_shape, input);

        return GpuWaterBed.UnitsOf(input.ElevationEdits);
    }

    // Every rejection of the input has come before. The bed goes first, as in the twin, so that it follows the
    // terrain whatever happens next (TD-489).
    private void StartOnTheGpu(long worldStep, WaterStepInput input, int substeps, (int Cell, int Units)[] edits)
    {
        try
        {
            _bed.Change(edits);
            // Before the upload of the bed, so that the channels follow the terrain too if it fails.
            _channels.Apply(input, _buffers.Current);
            UploadBed();
            _sources.Apply(input, _buffers.Water);
            AfterSources?.Invoke();
            _surface?.MarkChanged();
            _core.BeginStep(input, substeps);
        }
        catch (Exception failure)
        {
            // Water may have been taken with no step to move it (TD-488).
            _failure = $"Step {worldStep} failed at its start: {failure.Message} Load a state to go on.";
            throw;
        }
    }

    private int Run(int maxSubsteps)
    {
        var run = Math.Min(maxSubsteps, _pendingSubsteps);
        if (run > 0)
        {
            _core.Run(_substeps - _pendingSubsteps, run, ComputeEveryChunk);
            _pendingSubsteps -= run;
            _surface?.MarkChanged();
            if (_pendingSubsteps == 0)
            {
                FinishStep();
            }
        }

        return _pendingSubsteps;
    }

    private void FinishStep()
    {
        _summary.Record(_step, _summaryReads, _sources, _core, _riverInflow);
        _sheet.StepFinished(_step);
    }

    private WaterChunkSummary Valid(long step, byte[] bytes)
    {
        _failure = GpuWaterSummary.FaultOf(bytes, step);
        ThrowIfFailed();

        return _summary.Decode(step, bytes);
    }

    // The summaries in flight arrive now: a state is not exported past one that says it is invalid.
    private void ThrowIfAnyStepInvalid()
    {
        _summaryReads.SettleAll();
        _failure = _summaryReads.Arrived()
            .Select(read => GpuWaterSummary.FaultOf(read.Bytes, read.Step))
            .FirstOrDefault(fault => fault is not null);
        ThrowIfFailed();
    }

    private void ThrowIfFailed()
    {
        if (_failure is not null)
        {
            throw new InvalidOperationException(_failure);
        }
    }

    private void UploadBed()
    {
        BeforeBedUpload?.Invoke();
        _bed.Upload(_buffers);
    }

    // A new state: nothing read before it is of it.
    private void StartOver()
    {
        _pendingSubsteps = 0;
        UploadBed();
        _surface?.MarkChanged();
        _failure = null;
        _summaryReads.Clear();
        _sheet.Clear();
        _summary.Clear();
    }

    // The Compatibility renderer has no rendering device, and so no compute (ADR-0001 D2).
    private static RenderingDevice MainDevice() =>
        RenderingServer.GetRenderingDevice()
        ?? throw new NotSupportedException(
            "The water needs a GPU with compute shaders (Vulkan or Direct3D 12): this renderer has no rendering "
            + "device. Start the game with the Forward+ or Mobile renderer on a GPU that supports them.");

    private void ThrowIfMidStep()
    {
        if (_pendingSubsteps > 0)
        {
            throw new InvalidOperationException($"Step {_step} still has substeps to run.");
        }
    }
}
