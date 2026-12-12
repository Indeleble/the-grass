using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The CPU twin of the water solver (ADR-0001 D10). Every face is computed from the water and the flows of the
/// previous substep, so the result does not depend on the order of the cells. All borders are closed.
/// </summary>
public sealed class CpuWaterSolver : IWaterSolver
{
    // Water units of depth in one unit of elevation (0.1 mm): 0.1 L over a cell is 0.025 mm of sheet.
    private const long UnitsPerElevationUnit = (long)GridResolve.CellSizeMm * GridResolve.CellSizeMm / 1_000_000;

    private readonly GridShape _shape;
    private readonly long[] _bed;
    private readonly WaterSolverParameters _parameters;
    private readonly int[] _moves;
    private readonly Dictionary<long, WaterChunkSummary> _summaries = [];

    // The state the substep reads and the one it writes; they swap at the end of each substep.
    private WaterState _current;
    private WaterState _next;

    private SurfaceFlux? _flux;
    private int _pendingSubsteps;
    private long _step;
    private long? _requestedSheet;
    private WaterSheet? _sheet;

    /// <param name="bed">The effective bed of every cell: terrain plus obstacle.</param>
    public CpuWaterSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters, IPartitionRunner partitions)
    {
        ArgumentNullException.ThrowIfNull(partitions);
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(bed);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNotEqual(bed.Count, shape.CellCount, nameof(bed));

        _shape = shape;
        _parameters = parameters;
        _bed = bed.Select(level => level.Units * UnitsPerElevationUnit).ToArray();
        _moves = new int[shape.FaceCount];
        _current = new WaterState(shape);
        _next = new WaterState(shape);
    }

    public void Load(WaterState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Shape != _shape)
        {
            throw new ArgumentException("The state is of another grid.", nameof(state));
        }

        _current.CopyFrom(state);
        _pendingSubsteps = 0;
        _summaries.Clear();
        _requestedSheet = null;
        _sheet = null;
    }

    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        ThrowIfMidStep();
        ThrowIfNotSupported(input);

        _step = worldStep;
        _pendingSubsteps = substeps;
        _flux = new SurfaceFlux(_parameters, substeps);
    }

    public int Advance(int maxSubsteps)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSubsteps);

        var run = Math.Min(maxSubsteps, _pendingSubsteps);
        for (var i = 0; i < run; i++)
        {
            Substep(_flux!);
        }

        _pendingSubsteps -= run;
        if (run > 0 && _pendingSubsteps == 0)
        {
            FinishStep();
        }

        return _pendingSubsteps;
    }

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        _summaries.Remove(worldStep, out summary!);

    public WaterChunkSummary WaitSummary(long worldStep) =>
        TryTakeSummary(worldStep, out var summary)
            ? summary
            : throw new InvalidOperationException($"Step {worldStep} has not finished.");

    public void RequestSheet(long worldStep)
    {
        _requestedSheet = worldStep;
        if (worldStep == _step && _pendingSubsteps == 0)
        {
            CaptureSheet();
        }
    }

    public bool TryTakeSheet(out WaterSheet sheet)
    {
        sheet = _sheet!;
        _sheet = null;

        return sheet is not null;
    }

    public WaterState ExportState()
    {
        ThrowIfMidStep();

        var state = new WaterState(_shape);
        state.CopyFrom(_current);

        return state;
    }

    public void Dispose()
    {
        // Nothing to release: the twin only holds managed memory.
    }

    private void ThrowIfMidStep()
    {
        if (_pendingSubsteps > 0)
        {
            throw new InvalidOperationException($"Step {_step} still has substeps to run.");
        }
    }

    // Edits, sources and rain come with later stories; ignoring them would lose water without a word.
    private static void ThrowIfNotSupported(WaterStepInput input)
    {
        if (input.ElevationEdits.Count + input.Withdrawals.Count + input.Transfers.Count
            + input.Deposits.Count + input.Rain.Count > 0)
        {
            throw new NotSupportedException("The twin does not take step inputs yet.");
        }
    }

    private void Substep(SurfaceFlux flux)
    {
        var width = _shape.WidthCells;
        for (var cell = 0; cell < _shape.CellCount; cell++)
        {
            var x = cell % width;
            var z = cell / width;

            // East and south, in that order: the two faces a cell owns.
            MoveFace(flux, cell, 0, x + 1 < width ? cell + 1 : null);
            MoveFace(flux, cell, 1, z + 1 < _shape.HeightCells ? cell + width : null);
        }

        ApplyMoves();
        (_current, _next) = (_next, _current);
    }

    private void MoveFace(SurfaceFlux flux, int cell, int direction, int? neighbour)
    {
        var face = new FaceIndex((cell * 2) + direction);
        var move = default(FaceMove);
        if (neighbour is int other)
        {
            var memory = new FaceMemory(
                _current.FlowAt(face), NeighbourFlow(cell, other, direction), _current.RemainderAt(face));
            move = flux.Move(Side(cell), Side(other), memory);
        }

        _moves[face.Value] = move.Units;
        _next.SetFlow(face, move.Flow);
        _next.SetRemainder(face, move.Remainder);
    }

    private FaceSide Side(int cell)
    {
        var water = _current.WaterAt(new CellIndex(cell));

        return new FaceSide(_bed[cell] + water, _bed[cell], water);
    }

    // The mean old flow of the faces before and after this one in the same direction; at a border, its own.
    private double NeighbourFlow(int cell, int other, int direction)
    {
        var own = _current.FlowAt(new FaceIndex((cell * 2) + direction));
        var width = _shape.WidthCells;
        var stride = direction == 0 ? 1 : width;
        var along = direction == 0 ? cell % width : cell / width;
        var length = direction == 0 ? width : _shape.HeightCells;

        var before = along > 0 ? _current.FlowAt(new FaceIndex(((cell - stride) * 2) + direction)) : own;
        var after = along + 2 < length ? _current.FlowAt(new FaceIndex((other * 2) + direction)) : own;

        return 0.5 * (before + after);
    }

    private void ApplyMoves()
    {
        var width = _shape.WidthCells;
        for (var cell = 0; cell < _shape.CellCount; cell++)
        {
            // What a face takes from one cell is the same whole number it gives the other.
            var water = _current.WaterAt(new CellIndex(cell)) - _moves[cell * 2] - _moves[(cell * 2) + 1];
            water += cell % width > 0 ? _moves[(cell - 1) * 2] : 0;
            water += cell >= width ? _moves[((cell - width) * 2) + 1] : 0;

            _next.SetWater(new CellIndex(cell), water);
        }
    }

    private void FinishStep()
    {
        var chunks = new ChunkWater[_shape.ChunkCount];
        for (var cell = 0; cell < _shape.CellCount; cell++)
        {
            var water = _current.WaterAt(new CellIndex(cell));
            if (water > 0)
            {
                var chunk = _shape.ChunkOf(new CellIndex(cell)).Value;
                chunks[chunk] = With(chunks[chunk], cell, water);
            }
        }

        _summaries[_step] = new WaterChunkSummary(_step, chunks);
        if (_requestedSheet == _step)
        {
            CaptureSheet();
        }
    }

    // Depths round up, so that a film never reads as dry.
    private ChunkWater With(ChunkWater chunk, int cell, int water)
    {
        var depth = (int)((water + UnitsPerElevationUnit - 1) / UnitsPerElevationUnit);
        var surface = new Elevation((int)(_bed[cell] / UnitsPerElevationUnit) + depth);
        var highest = chunk.WetCells == 0 || surface.Units > chunk.MaxSurface.Units ? surface : chunk.MaxSurface;

        return new ChunkWater(
            Math.Max(chunk.MaxDepthTenthsOfMillimetre, depth),
            chunk.VolumeUnits + water,
            chunk.WetCells + 1,
            highest);
    }

    private void CaptureSheet()
    {
        var water = new int[_shape.CellCount];
        for (var cell = 0; cell < water.Length; cell++)
        {
            water[cell] = _current.WaterAt(new CellIndex(cell));
        }

        _sheet = new WaterSheet(_step, water);
        _requestedSheet = null;
    }
}
