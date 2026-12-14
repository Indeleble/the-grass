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
/// (ADR-0012, «Determinismo»).
/// </summary>
public sealed class GpuWaterSolver : IWaterSolver
{
    private const string PendingCore = "The GPU runs no substep yet: that is hydrology 029b and 029c.";

    // The one climate region of the valley (StormRain.ValleyRegion of the twin, which is internal to Simulation).
    private const int ValleyRegion = 0;

    private readonly GridShape _shape;
    private readonly int[] _bedUnits;
    private readonly GpuWaterBuffers _buffers;
    private readonly GpuWaterSources _sources;

    /// <param name="bed">The effective bed of every cell: terrain plus obstacle.</param>
    /// <param name="parameters">Those of data/; the steps of hydrology 029b read them.</param>
    /// <exception cref="NotSupportedException">A device without compute.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A bed beyond the 32 bits of the GPU.</exception>
    public GpuWaterSolver(GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(bed);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNotEqual(bed.Count, shape.CellCount, nameof(bed));

        _shape = shape;
        _bedUnits = bed.Select(BedUnits).ToArray();
        var device = MainDevice();
        _buffers = new GpuWaterBuffers(device, shape, _bedUnits);
        try
        {
            _sources = new GpuWaterSources(device, _buffers.Water, shape.CellCount);
        }
        catch
        {
            _buffers.Dispose();
            throw;
        }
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
        _buffers.Upload(water, flowBits, remainders);
    }

    /// <summary>
    /// Applies the sources of the step on the GPU, before any substep, as the twin does at its first: every
    /// extraction, then the arrivals, then the rain. The elevation edits, the chunks the inputs wake and the
    /// substeps are hydrology 029b.
    /// </summary>
    /// <exception cref="NotSupportedException">The rain of a region other than the valley's, as in the twin.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map.</exception>
    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        if (input.Rain.Any(rain => rain.Region != ValleyRegion))
        {
            throw new NotSupportedException("The GPU only takes the rain of the one climate region of the valley.");
        }

        ThrowIfBeyondTheMap(input);
        _sources.Apply(input);
    }

    public int Advance(int maxSubsteps) => throw new NotImplementedException(PendingCore);

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        throw new NotImplementedException(PendingCore);

    public WaterChunkSummary WaitSummary(long worldStep) => throw new NotImplementedException(PendingCore);

    public void RequestSheet(long worldStep) => throw new NotImplementedException(PendingCore);

    public bool TryTakeSheet(out WaterSheet sheet) => throw new NotImplementedException(PendingCore);

    /// <summary>Blocking: one read per buffer.</summary>
    public WaterState ExportState()
    {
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

    /// <summary>A seam for the harness: every chunk is computed, the reference of the activation.</summary>
    internal bool ComputeEveryChunk { get; init; }

    /// <summary>Blocking, for the harness only: the units that left through the outlets in the last step.</summary>
    internal long ReadOutflow() => throw new NotImplementedException(PendingCore);

    /// <summary>Blocking, for the harness only: the chunks the last activation pass chose, ascending.</summary>
    internal int[] ActiveChunkList() => throw new NotImplementedException(PendingCore);

    /// <summary>For the harness only: the carry of the core on each movement, remainder and donor cap.</summary>
    internal (int[] Units, int[] Remainders) ProbeCarry(float[] movements, int[] remainders, int[] caps) =>
        throw new NotImplementedException(PendingCore);

    // The sources first: their uniform set holds the water buffer.
    public void Dispose()
    {
        _sources.Dispose();
        _buffers.Dispose();
    }

    // The Compatibility renderer has no rendering device, and so no compute (ADR-0001 D2).
    private static RenderingDevice MainDevice() =>
        RenderingServer.GetRenderingDevice()
        ?? throw new NotSupportedException(
            "The water needs a GPU with compute shaders (Vulkan or Direct3D 12): this renderer has no rendering "
            + "device. Start the game with the Forward+ or Mobile renderer on a GPU that supports them.");

    // The sources check the cells they write; the edits and the outlets, which the GPU uses only from hydrology
    // 029b, are checked here, so that the GPU rejects every input the twin rejects.
    private void ThrowIfBeyondTheMap(WaterStepInput input)
    {
        foreach (var cell in input.ElevationEdits.Select(edit => edit.Cell).Concat(input.Outlets))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, _shape.CellCount, nameof(input));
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
