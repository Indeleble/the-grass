using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The CPU twin of the water solver (ADR-0001 D10). Every face is computed from the water and the flows of the
/// previous substep, so the result does not depend on the order of the cells nor on the threads. Only the active
/// chunks are computed, one partition each. All borders are closed.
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
    private readonly IPartitionRunner _partitions;
    private readonly ActiveChunks _active;

    // Cached, so that a substep allocates nothing of its own.
    private readonly Action<int> _moveChunk;
    private readonly Action<int> _applyChunk;
    private readonly Predicate<int> _holdsWater;
    private readonly Action<int> _clearChunk;
    private readonly Action<int> _moveFaces;
    private readonly Action<int> _applyMoves;
    private readonly Action<int> _clearCell;

    // The state the substep reads and the one it writes; they swap at the end of each substep.
    private WaterState _current;
    private WaterState _next;

    // The step under way: its input, what its sources got and its flux equation.
    private WaterStepInput? _input;
    private ServedWater? _served;
    private SurfaceFlux? _flux;
    private int _substeps;
    private int _pendingSubsteps;
    private long _step;
    private long? _requestedSheet;
    private WaterSheet? _sheet;

    /// <param name="bed">The effective bed of every cell: terrain plus obstacle.</param>
    /// <exception cref="ArgumentException">An activation period longer than the side of a chunk.</exception>
    public CpuWaterSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters, IPartitionRunner partitions)
    {
        ArgumentNullException.ThrowIfNull(partitions);
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(bed);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNotEqual(bed.Count, shape.CellCount, nameof(bed));
        ThrowIfWaterCouldOutrunTheActiveChunks(shape, parameters);

        _partitions = partitions;
        _active = new ActiveChunks(shape);
        _moveFaces = MoveFaces;
        _applyMoves = ApplyMoves;
        _clearCell = ClearCell;
        _moveChunk = position => ForEachCell(_active[position], _moveFaces);
        _applyChunk = position => ForEachCell(_active[position], _applyMoves);
        _holdsWater = HoldsWater;
        _clearChunk = chunk => ForEachCell(chunk, _clearCell);
        _shape = shape;
        _parameters = parameters;
        _bed = bed.Select(BedUnits).ToArray();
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
        _active.ActivateAll();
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

        WaterSources.ThrowIfBeyondTheMap(_shape, input);

        _step = worldStep;
        _input = input;
        _substeps = substeps;
        _pendingSubsteps = substeps;
        _flux = new SurfaceFlux(_parameters, substeps);
    }

    public int Advance(int maxSubsteps)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSubsteps);

        var run = Math.Min(maxSubsteps, _pendingSubsteps);
        var done = _substeps - _pendingSubsteps;
        for (var i = 0; i < run; i++)
        {
            Substep(done + i);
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

    // Rain comes with a later story; ignoring it would lose water without a word.
    private static void ThrowIfNotSupported(WaterStepInput input)
    {
        if (input.Rain.Count > 0)
        {
            throw new NotSupportedException("The twin does not take rain yet.");
        }
    }

    private static long BedUnits(Elevation bed) => bed.Units * UnitsPerElevationUnit;

    // The water of an edited cell stays in it: its surface moves with the bed and leaves through the faces.
    private void ApplyElevationEdits()
    {
        foreach (var edit in _input!.ElevationEdits)
        {
            _bed[edit.Cell.Value] = BedUnits(edit.Bed);
        }
    }

    // Water crosses at most one face per substep: within a period no longer than a chunk it cannot leave the
    // chunks around the ones that held it.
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

    // The index of the substep within the step, not within the call, sets the pace of the activation.
    private void Substep(int index)
    {
        // Edits and sources go in once, before the chunks of the first substep are chosen.
        if (index == 0)
        {
            ApplyElevationEdits();
            _served = WaterSources.Apply(_current, _input!);
        }

        if (index % _parameters.ActivationPeriodSubsteps == 0)
        {
            var inputs = index == 0 ? WaterSources.Chunks(_shape, _input!) : [];
            _active.Refresh(_holdsWater, inputs, _clearChunk);
        }

        // Every flow has to be known before any water changes.
        _partitions.Run(_active.Count, _moveChunk);
        _partitions.Run(_active.Count, _applyChunk);
        (_current, _next) = (_next, _current);
    }

    private int FirstCell(int chunk)
    {
        var side = _shape.ChunkSideCells;

        return (chunk / _shape.ChunksX * side * _shape.WidthCells) + (chunk % _shape.ChunksX * side);
    }

    private void ForEachCell(int chunk, Action<int> visit)
    {
        var side = _shape.ChunkSideCells;
        var width = _shape.WidthCells;
        var first = FirstCell(chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                visit(first + (row * width) + column);
            }
        }
    }

    // Stops at the first wet cell, without a closure: it runs for every active chunk at each activation.
    private bool HoldsWater(int chunk)
    {
        var side = _shape.ChunkSideCells;
        var first = FirstCell(chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                if (_current.WaterAt(new CellIndex(first + (row * _shape.WidthCells) + column)) > 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // An inactive chunk is left dry and still in both states, so that skipping it changes nothing.
    private void ClearCell(int cell)
    {
        _moves[cell * 2] = 0;
        _moves[(cell * 2) + 1] = 0;
        _current.ClearCell(cell);
        _next.ClearCell(cell);
    }

    // East and south, in that order: the two faces a cell owns.
    private void MoveFaces(int cell)
    {
        var width = _shape.WidthCells;
        MoveFace(_flux!, cell, 0, (cell % width) + 1 < width ? cell + 1 : null);
        MoveFace(_flux!, cell, 1, (cell / width) + 1 < _shape.HeightCells ? cell + width : null);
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

    private void ApplyMoves(int cell)
    {
        var width = _shape.WidthCells;

        // What a face takes from one cell is the same whole number it gives the other.
        var water = _current.WaterAt(new CellIndex(cell)) - _moves[cell * 2] - _moves[(cell * 2) + 1];
        water += cell % width > 0 ? _moves[(cell - 1) * 2] : 0;
        water += cell >= width ? _moves[((cell - width) * 2) + 1] : 0;

        _next.SetWater(new CellIndex(cell), water);
    }

    private void FinishStep()
    {
        // The chunks left out are dry, which is what an empty summary says.
        var chunks = new ChunkWater[_shape.ChunkCount];
        for (var i = 0; i < _active.Count; i++)
        {
            var chunk = _active[i];
            ForEachCell(chunk, cell =>
            {
                var water = _current.WaterAt(new CellIndex(cell));
                if (water > 0)
                {
                    chunks[chunk] = With(chunks[chunk], cell, water);
                }
            });
        }

        _summaries[_step] = new WaterChunkSummary(_step, chunks)
        {
            ServedWithdrawals = Array.AsReadOnly(_served!.Withdrawals),
            ServedTransfers = Array.AsReadOnly(_served.Transfers),
        };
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
