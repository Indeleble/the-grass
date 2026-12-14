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
    private const string PendingReads = "The summary and the sheet of the GPU are hydrology 029c.";

    // The one climate region of the valley (StormRain.ValleyRegion of the twin, which is internal to Simulation).
    private const int ValleyRegion = 0;

    private readonly GridShape _shape;
    private readonly int[] _bedUnits;
    private readonly GpuWaterBuffers _buffers;
    private readonly GpuWaterSources _sources;
    private readonly GpuWaterCore _core;

    private long _step;
    private int _substeps;
    private int _pendingSubsteps;
    private bool _disposed;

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
        try
        {
            _sources = new GpuWaterSources(device, shape.CellCount);
            _core = new GpuWaterCore(device, _buffers, shape, parameters);
        }
        catch
        {
            _sources?.Dispose();
            _buffers.Dispose();
            throw;
        }
    }

    /// <summary>A seam for the harness: every chunk is computed, the reference of the activation.</summary>
    internal bool ComputeEveryChunk { get; init; }

    /// <summary>For the harness only: uploads the buffers without the checks of a <see cref="WaterState"/>, so
    /// that a NaN or a negative water reaches the GPU.</summary>
    internal void LoadUnchecked(int[] water, uint[] flowBits, int[] remainders) =>
        throw new NotImplementedException(PendingReads);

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
        _buffers.Upload(water, flowBits, remainders);
        _pendingSubsteps = 0;
    }

    /// <summary>
    /// Applies the edits of the bed and the sources of the step on the GPU, before any substep, as the twin does at
    /// its first: every extraction, then the arrivals, then the rain.
    /// </summary>
    /// <exception cref="InvalidOperationException">The step before still has substeps to run.</exception>
    /// <exception cref="NotSupportedException">The rain of a region other than the valley's, as in the twin.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map, or an edited bed beyond the
    /// 32 bits of the GPU.</exception>
    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        ThrowIfMidStep();
        if (input.Rain.Any(rain => rain.Region != ValleyRegion))
        {
            throw new NotSupportedException("The GPU only takes the rain of the one climate region of the valley.");
        }

        ThrowIfBeyondTheMap(input);
        var edits = input.ElevationEdits.Select(edit => (edit.Cell.Value, Units: BedUnits(edit.Bed))).ToArray();
        _sources.Apply(input, _buffers.Water);
        ApplyElevationEdits(edits);
        _core.BeginStep(input, substeps);
        _step = worldStep;
        _substeps = substeps;
        _pendingSubsteps = substeps;
    }

    public int Advance(int maxSubsteps)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSubsteps);

        var run = Math.Min(maxSubsteps, _pendingSubsteps);
        if (run > 0)
        {
            _core.Run(_substeps - _pendingSubsteps, run, ComputeEveryChunk);
            _pendingSubsteps -= run;
        }

        return _pendingSubsteps;
    }

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        throw new NotImplementedException(PendingReads);

    public WaterChunkSummary WaitSummary(long worldStep) => throw new NotImplementedException(PendingReads);

    public void RequestSheet(long worldStep) => throw new NotImplementedException(PendingReads);

    public bool TryTakeSheet(out WaterSheet sheet) => throw new NotImplementedException(PendingReads);

    public WaterSheet WaitSheet(long worldStep) => throw new NotImplementedException(PendingReads);

    /// <summary>Blocking: one read per buffer.</summary>
    /// <exception cref="InvalidOperationException">The step still has substeps to run.</exception>
    public WaterState ExportState()
    {
        ThrowIfMidStep();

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
    /// many cell sums overflowed int32. The asynchronous read is hydrology 029c.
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

    // The core and the sources first: their uniform sets hold the buffers of the state. A second call does
    // nothing, so that freeing a RID twice writes no error.
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _core.Dispose();
        _sources.Dispose();
        _buffers.Dispose();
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

    // The sources check the cells they write; the edits and the outlets are checked here, so that the GPU rejects
    // every input the twin rejects.
    private void ThrowIfBeyondTheMap(WaterStepInput input)
    {
        foreach (var cell in input.ElevationEdits.Select(edit => edit.Cell).Concat(input.Outlets))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, _shape.CellCount, nameof(input));
        }
    }

    // The water of an edited cell stays in it: its surface moves with the bed and leaves through the faces.
    private void ApplyElevationEdits((int Cell, int Units)[] edits)
    {
        foreach (var (cell, units) in edits)
        {
            _bedUnits[cell] = units;
            _buffers.UpdateBed(cell, units);
        }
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
