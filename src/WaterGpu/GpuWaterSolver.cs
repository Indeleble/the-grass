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

/// <summary>
/// The water solver on the main rendering device of Godot (ADR-0001 D2 and D13). It holds the working copy only:
/// no rules, no parameters of its own, no decisions. The state it exports is the state it was loaded with
/// (ADR-0012, «Determinismo»). A step runs as in the twin: the edits and the sources once, then the substeps,
/// each with the activation of its chunks, the faces, the movements and the outlets.
/// </summary>
public sealed class GpuWaterSolver : IWaterSolver
{
    // The one climate region of the valley (StormRain.ValleyRegion of the twin, which is internal to Simulation).
    private const int ValleyRegion = 0;

    private readonly GridShape _shape;
    private readonly int[] _bedUnits;

    // Edited cells whose new bed has not reached the GPU yet.
    private readonly List<int> _bedToUpload = [];
    private readonly GpuWaterBuffers _buffers;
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
        ThrowIfWaterCouldOutrunTheActiveChunks(shape, parameters);

        _shape = shape;
        _bedUnits = bed.Select(BedUnits).ToArray();
        var device = MainDevice();
        _buffers = new GpuWaterBuffers(device, shape, _bedUnits);
        _summaryReads = new GpuWaterReadback(device);
        _sheet = new GpuWaterSheetReads(device, _buffers, shape.CellCount);
        try
        {
            _sources = new GpuWaterSources(device, shape.CellCount);
            _core = new GpuWaterCore(device, _buffers, shape, parameters);
            _summary = new GpuWaterSummary(device, _buffers, shape);
            _surface = GpuWaterSurface.IsSupported(device) ? new GpuWaterSurface(device, _buffers, shape) : null;
        }
        catch
        {
            _summary?.Dispose();
            _core?.Dispose();
            _sources?.Dispose();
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
        StartOver();
    }

    /// <summary>For the harness only: the summary of the loaded state as if <paramref name="step"/> had just ended,
    /// as the core caps every flow and a loaded NaN would not outlive a step.</summary>
    internal void SummarizeLoaded(long step)
    {
        _step = step;
        FinishStep();
    }

    /// <exception cref="ArgumentException">A state of another grid, or a cell whose bed × 4 + water does not fit
    /// 32 bits (the twin, with long, has no such limit). Nothing changes on the GPU.</exception>
    public void Load(WaterState state)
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
        ThrowIfASurfaceOverflows(water);

        // From here a failure leaves part of each state on the GPU (TD-488); the end of the load clears this.
        _failure = "A load failed half way. Load a state to go on.";
        _buffers.Upload(water, flowBits, remainders);
        StartOver();
    }

    /// <summary>
    /// Applies the edits of the bed and the sources of the step on the GPU, before any substep, as the twin does at
    /// its first: every extraction, then the arrivals, then the rain. A rejected input changes nothing; a failure
    /// after that leaves the solver invalid until the next load, which keeps the edited bed.
    /// </summary>
    /// <exception cref="InvalidOperationException">The step before still has substeps to run, or the solver is
    /// invalid.</exception>
    /// <exception cref="NotSupportedException">The rain of a region other than the valley's, as in the twin, any
    /// channel edit or any work of the soil.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map, or an edited bed beyond the
    /// 32 bits of the GPU.</exception>
    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        ThrowIfFailed();
        ThrowIfMidStep();
        if (input.Rain.Any(rain => rain.Region != ValleyRegion))
        {
            throw new NotSupportedException("The GPU only takes the rain of the one climate region of the valley.");
        }

        // Ignoring them would lose the ditches without a word (obras hidráulicas 002; the GPU gets them in 011).
        if (input.ChannelEdits.Count > 0)
        {
            throw new NotSupportedException("The GPU solver has no channels yet: use the twin for a map with ditches.");
        }

        // Nor its soil: that water would neither enter the map nor be missed (hydrology 039c brings it).
        if (HasSoilWork(input))
        {
            throw new NotSupportedException("The GPU solver has no soil moisture yet: use the twin for a map with it.");
        }

        ThrowIfBeyondTheMap(input);
        var edits = input.ElevationEdits.Select(edit => (edit.Cell.Value, Units: BedUnits(edit.Bed))).ToArray();
        StartOnTheGpu(worldStep, input, substeps, edits);
        _step = worldStep;
        _substeps = substeps;
        _pendingSubsteps = substeps;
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
        _sheet.Request(worldStep, _pendingSubsteps == 0 ? _step : null);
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
        _buffers.Dispose();
    }

    private static bool HasSoilWork(WaterStepInput input) =>
        input.SoilGround is not null || input.SoilSubstep is not null || input.Storm is not null
        || input.SoilAdditions.Count > 0 || input.PercolationFactorsQ16.Count > 0;

    // Every rejection of the input has come before. The bed goes first, as in the twin, so that it follows the
    // terrain whatever happens next (TD-489).
    private void StartOnTheGpu(long worldStep, WaterStepInput input, int substeps, (int Cell, int Units)[] edits)
    {
        try
        {
            ApplyElevationEdits(edits);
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

    // Water crosses at most one face per substep: within a period no longer than a chunk it cannot leave the
    // chunks around the ones that held it. The same check and error as the twin (rule 6 of the activation).
    private static void ThrowIfWaterCouldOutrunTheActiveChunks(GridShape shape, WaterSolverParameters parameters)
    {
        var period = parameters.ActivationPeriodSubsteps;
        if (period < 1 || period > shape.ChunkSideCells)
        {
            throw new ArgumentException(
                $"An activation period of {period} substeps does not fit chunks of {shape.ChunkSideCells} cells.",
                nameof(parameters));
        }
    }

    private void ThrowIfMidStep()
    {
        if (_pendingSubsteps > 0)
        {
            throw new InvalidOperationException($"Step {_step} still has substeps to run.");
        }
    }

    // Every cell is checked here, before anything changes, so that the GPU rejects every input the twin rejects and
    // a rejected one leaves the bed and the solver as they were.
    private void ThrowIfBeyondTheMap(WaterStepInput input)
    {
        var cells = input.ElevationEdits.Select(edit => edit.Cell)
            .Concat(input.Outlets)
            .Concat(input.Withdrawals.Select(withdrawal => withdrawal.Cell))
            .Concat(input.Transfers.Select(transfer => transfer.Source))
            .Concat(input.Transfers.Select(transfer => transfer.Destination))
            .Concat(input.Deposits.Concat(input.RiverInflows).Select(deposit => deposit.Cell));
        foreach (var cell in cells)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, _shape.CellCount, nameof(input));
        }
    }

    // The water of an edited cell stays in it: its surface moves with the bed and leaves through the faces.
    // The whole copy changes before any upload, so that a load can upload what a failure left behind.
    private void ApplyElevationEdits((int Cell, int Units)[] edits)
    {
        foreach (var (cell, units) in edits)
        {
            _bedUnits[cell] = units;
            _bedToUpload.Add(cell);
        }

        UploadBed();
    }

    private void UploadBed()
    {
        BeforeBedUpload?.Invoke();
        foreach (var cell in _bedToUpload)
        {
            _buffers.UpdateBed(cell, _bedUnits[cell]);
        }

        _bedToUpload.Clear();
    }

    private static int BedUnits(Elevation bed)
    {
        var units = bed.Units * WaterKernelCoefficients.UnitsPerElevationUnit;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(units, int.MaxValue, nameof(bed));
        ArgumentOutOfRangeException.ThrowIfLessThan(units, int.MinValue, nameof(bed));

        return (int)units;
    }

    // The GPU adds bed and water in int32 (I5 of the equivalence review); water is never negative, so only the
    // top can overflow.
    private void ThrowIfASurfaceOverflows(int[] water)
    {
        for (var cell = 0; cell < water.Length; cell++)
        {
            if ((long)_bedUnits[cell] + water[cell] > int.MaxValue)
            {
                throw new ArgumentException(
                    $"Cell {cell}: bed {_bedUnits[cell]} plus water {water[cell]} does not fit the 32 bits of the "
                    + "GPU.",
                    nameof(water));
            }
        }
    }
}
