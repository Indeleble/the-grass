using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

// The GPU harness compares the chunks the GPU chooses with those of the twin (hidrología 044, CA-HID044-8).
[assembly: InternalsVisibleTo("WaterGpu.Harness")]

namespace TheGrass.Simulation.Water;

/// <summary>
/// The CPU twin of the water solver (ADR-0001 D10). Every face is computed from the water and the flows of the
/// previous substep, so the result does not depend on the order of the cells nor on the threads. Only the active
/// chunks are computed, one partition each. All borders are closed; water leaves only through the outlet cells of
/// the input, emptied after every substep (the free outfall of the water spikes).
/// </summary>
public sealed class CpuWaterSolver : IWaterSolver
{
    // An alias for the classes that read it from here; the value lives in WaterKernelCoefficients.
    internal const long UnitsPerElevationUnit = WaterKernelCoefficients.UnitsPerElevationUnit;

    private readonly GridShape _shape;
    private readonly long[] _bed;
    private readonly WaterSolverParameters _parameters;
    private readonly int[] _moves;
    private readonly FaceMoves _faces;
    private readonly DepthCubeRoots _cubeRoots = new();
    private readonly Dictionary<long, WaterChunkSummary> _summaries = [];

    // The channels received, by face (ADR-0020 D3).
    private readonly SortedDictionary<int, ChannelFace> _channels = [];
    private readonly DitchCells _ditches;
    private readonly IPartitionRunner _partitions;
    private readonly ActiveChunks _active;
    private readonly WaterChunkSummarizer _summarizer;
    private readonly SoilStep _soil;

    // The reach of water above a film in each cell of a chunk, by its place within the chunk (D103).
    private readonly int[] _cellReaches;

    // Cached, so that a substep allocates nothing of its own.
    private readonly Action<int> _moveChunk;
    private readonly Action<int> _applyChunk;
    private readonly Func<int, int> _reachOf;
    private readonly Action<int> _stillChunk;
    private readonly Action<int> _stillCell;
    private readonly Action<int> _stillSummary;

    // The state the substep reads and the one it writes; they swap at the end of each substep.
    private WaterState _current;
    private WaterState _next;

    // The step under way: its input, what its sources got and its flux equation.
    private WaterStepInput? _input;
    private WaterStepInput? _reaching;
    private ServedWater? _served;
    private long _outflow;
    private SurfaceFlux? _flux;
    private List<int> _outletChunks = [];
    private int _substeps;
    private int _pendingSubsteps;
    private long _step;

    // False until a step begins after a load: then no step is past, nor has any ended.
    private bool _begunSinceLoad;

    // From a load until its first input is applied, which brings the whole table of channels.
    private bool _tablePending;
    private long? _requestedSheet;
    private WaterSheet? _sheet;
    private bool _failed;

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
        _shape = shape;
        _active = new ActiveChunks(shape);
        _stillCell = StillCell;
        _moveChunk = MoveChunk;
        _applyChunk = position => ApplyChunk(_active[position]);
        _reachOf = ReachOf;
        _stillChunk = StillChunk;
        _stillSummary = chunk => _summarizer!.Still(chunk, _current!);
        _soil = new SoilStep(shape, partitions);
        _parameters = parameters;
        _bed = bed.Select(BedUnits).ToArray();
        _cellReaches = ActiveChunks.ReachOfCells(
            shape.ChunkSideCells, new WaterKernelCoefficients(parameters, 1).ActivationReachCells);
        _moves = new int[shape.FaceCount];
        _ditches = new DitchCells(shape, _bed, _channels);
        _summarizer = new WaterChunkSummarizer(shape, _bed, _ditches);
        _faces = new FaceMoves(shape, _bed, _moves, _ditches, _channels);
        _current = new WaterState(shape);
        _next = new WaterState(shape);
    }

    /// <summary>A seam for the tests: every chunk is computed, the reference the films are checked against.</summary>
    internal bool ComputeEveryChunk { get; init; }

    /// <summary>The chunks the last activation pass chose, in ascending order.</summary>
    internal int[] ActiveChunkList()
    {
        var chunks = new int[_active.Count];
        for (var i = 0; i < chunks.Length; i++)
        {
            chunks[i] = _active[i];
        }

        Array.Sort(chunks);

        return chunks;
    }

    /// <summary>The faces with channel received so far.</summary>
    internal int ChannelCount => _channels.Count;

    /// <returns>False if the face has no channel.</returns>
    internal bool TryGetChannel(FaceIndex face, out ChannelFace channel) =>
        _channels.TryGetValue(face.Value, out channel);

    /// <summary>A seam for the tests: the water after the last substep run, also in the middle of a step.</summary>
    internal WaterState Current => _current;

    /// <summary>The ditches derived from the channels and the bed.</summary>
    internal DitchCells Ditches => _ditches;

    /// <summary>A seam for the tests: the summaries of finished steps that nobody has taken yet.</summary>
    internal int PendingSummaryCount => _summaries.Count;

    /// <summary>What the soil substeps have taken off the map since the last load.</summary>
    internal SoilLosses SoilLosses => _soil.Losses;

    public void Load(WaterState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Shape != _shape)
        {
            throw new ArgumentException("The state is of another grid.", nameof(state));
        }

        if (!_failed)
        {
            ThrowIfMidStep();
        }

        _soil.Load(state);
        _current.CopyFrom(state);

        // Both states of a substep have the same faces with channel.
        _next.CopyChannelsFrom(state);

        // The first input after a load sends every channel of the grid.
        _tablePending = true;
        _channels.Clear();
        _ditches.Clear();
        _active.ActivateAll();
        _pendingSubsteps = 0;
        _summaries.Clear();
        _begunSinceLoad = false;
        _requestedSheet = null;
        _sheet = null;
        _failed = false;
    }

    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        ThrowIfFailed();
        ThrowIfMidStep();
        ThrowIfNotSupported(input);

        _soil.ThrowIfNotFitting(input);
        var reaching = SoilStep.Reaching(input);
        WaterSources.ThrowIfBeyondTheMap(_shape, reaching);
        ThrowIfAnyFaceIsBeyondTheMap(input);
        WaterSources.ThrowIfAnyCellWouldOverflow(_current, reaching);

        _step = worldStep;
        _begunSinceLoad = true;
        _input = input;
        _reaching = reaching;
        _substeps = substeps;
        _pendingSubsteps = substeps;
        _outflow = 0;
        _flux = new SurfaceFlux(_parameters, substeps, _cubeRoots);
        _outletChunks = WaterSources.OutletChunks(_shape, input);
    }

    public int Advance(int maxSubsteps)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSubsteps);
        ThrowIfFailed();

        try
        {
            return Run(maxSubsteps);
        }
        catch
        {
            // Half a step is no state at all: running it again would take the sources twice.
            _failed = true;
            throw;
        }
    }

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
    {
        ThrowIfFailed();

        return _summaries.Remove(worldStep, out summary!);
    }

    public WaterChunkSummary WaitSummary(long worldStep) =>
        TryTakeSummary(worldStep, out var summary)
            ? summary
            : throw new InvalidOperationException($"Step {worldStep} has not finished.");

    public void RequestSheet(long worldStep)
    {
        ThrowIfFailed();
        if (_begunSinceLoad && worldStep < _step)
        {
            throw new InvalidOperationException(
                $"No sheet of step {worldStep} can be taken any more: step {_step} has begun since.");
        }

        _requestedSheet = worldStep;
        if (_begunSinceLoad && worldStep == _step && _pendingSubsteps == 0)
        {
            CaptureSheet();
        }
    }

    public bool TryTakeSheet(out WaterSheet sheet)
    {
        ThrowIfFailed();
        sheet = _sheet!;
        _sheet = null;

        return sheet is not null;
    }

    // The twin captures the sheet when its step ends: there is nothing to wait for, only something to hand over.
    public WaterSheet WaitSheet(long worldStep)
    {
        ThrowIfFailed();

        return _sheet?.Step == worldStep && TryTakeSheet(out var sheet)
            ? sheet
            : throw new InvalidOperationException($"No sheet of step {worldStep} was asked for and finished.");
    }

    public WaterState ExportState()
    {
        ThrowIfFailed();
        ThrowIfMidStep();

        var state = _soil.Export();
        state.CopyFrom(_current);

        return state;
    }

    public bool RunsSoilMoisture => true;

    public IReadOnlyList<uint> TakePercolation()
    {
        ThrowIfFailed();
        ThrowIfMidStep();

        return _soil.TakePercolation();
    }

    public void Dispose()
    {
        // Nothing to release: the twin only holds managed memory.
    }

    private int Run(int maxSubsteps)
    {
        var run = Math.Min(maxSubsteps, _pendingSubsteps);
        var done = _substeps - _pendingSubsteps;
        for (var i = 0; i < run; i++)
        {
            Substep(done + i);
        }

        _pendingSubsteps -= run;
        if (run > 0 && _pendingSubsteps == 0)
        {
            RunSoil();
            FinishStep();
        }

        return _pendingSubsteps;
    }

    private void ThrowIfFailed()
    {
        if (_failed)
        {
            throw new InvalidOperationException($"Step {_step} failed half way; load a state to go on.");
        }
    }

    private void ThrowIfMidStep()
    {
        if (_pendingSubsteps > 0)
        {
            throw new InvalidOperationException($"Step {_step} still has substeps to run.");
        }
    }

    // There is one climate region; dropping the rain of another would lose water without a word.
    private static void ThrowIfNotSupported(WaterStepInput input)
    {
        if (input.Rain.Any(rain => rain.Region != StormRain.ValleyRegion))
        {
            throw new NotSupportedException("The twin only takes the rain of the one climate region of the valley.");
        }
    }

    private static long BedUnits(Elevation bed) => bed.Units * UnitsPerElevationUnit;

    // The edits are by face, so the last is the highest.
    private void ThrowIfAnyFaceIsBeyondTheMap(WaterStepInput input)
    {
        if (input.ChannelEdits.Count > 0 && input.ChannelEdits[^1].Face.Value >= _shape.FaceCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(input), input.ChannelEdits[^1].Face.Value, "A channel edit on a face beyond the map.");
        }
    }

    // The water of an edited cell stays in it: its surface moves with the bed, or with its ditch, and leaves through
    // the faces.
    private void ApplyEdits()
    {
        foreach (var edit in _input!.ElevationEdits)
        {
            _bed[edit.Cell.Value] = BedUnits(edit.Bed);
            _ditches.UpdateBed(edit.Cell);
        }

        foreach (var edit in _input.ChannelEdits)
        {
            if (edit.Channel is { } channel)
            {
                PutChannel(edit.Face, channel);
            }
            else
            {
                _channels.Remove(edit.Face.Value);
                ForgetChannelFlow(edit.Face);
            }

            _ditches.UpdateFace(edit.Face);
        }

        if (_tablePending)
        {
            _tablePending = false;
            ForgetFlowsWithoutARow();
        }
    }

    private void PutChannel(FaceIndex face, in ChannelFace channel)
    {
        _channels[face.Value] = channel;
        if (channel.OpeningPermille == 0)
        {
            // A shut gate: otherwise it would give back its old flow on opening again (ADR-0020 D1).
            ForgetChannelFlow(face);
        }

        _current.AddChannel(face);
        _next.AddChannel(face);
    }

    private void ForgetChannelFlow(FaceIndex face)
    {
        _current.RemoveChannel(face);
        _next.RemoveChannel(face);
    }

    // A row that went between the last step and the save: its flow was saved, but no removal will come for it.
    private void ForgetFlowsWithoutARow()
    {
        for (var position = _current.ChannelCount - 1; position >= 0; position--)
        {
            var face = _current.ChannelFaceAt(position);
            if (!_channels.ContainsKey(face.Value))
            {
                ForgetChannelFlow(face);
            }
        }
    }

    // Water crosses at most one face per substep: within a period no longer than a chunk it cannot go beyond the
    // neighbours of the ones that held it.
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
            ApplyEdits();
            _served = WaterSources.Apply(_current, _input!);
            _soil.Begin(_input!, _current);
        }

        if (index % _parameters.ActivationPeriodSubsteps == 0)
        {
            var inputs = index == 0 ? FirstChunks() : _outletChunks;
            _active.Refresh(_reachOf, inputs, _stillChunk);
        }

        // Every flow has to be known before any water changes.
        _partitions.Run(_active.Count, _moveChunk);
        _partitions.Run(_active.Count, _applyChunk);
        _outflow += WaterSources.Drain(_next, _input!.Outlets);
        (_current, _next) = (_next, _current);
    }

    // A new channel may let out water that was too shallow to keep its chunk active.
    private List<int> FirstChunks()
    {
        var chunks = WaterSources.Chunks(_shape, _reaching!);
        foreach (var edit in _input!.ChannelEdits)
        {
            chunks.Add(_shape.ChunkOf(new CellIndex(edit.Face.Value / 2)).Value);
        }

        return chunks;
    }

    // After the water of the step (ADR-0013 D2). It changes the sheet of every chunk, also of those left out: both
    // states and their kept summaries follow. An active chunk writes both again before anyone reads them.
    private void RunSoil()
    {
        if (_input!.SoilSubstep is not { } substep)
        {
            return;
        }

        _soil.Run(substep, _input.PercolationFactorsQ16, _current);
        _next.CopyWaterFrom(_current);
        _partitions.Run(_shape.ChunkCount, _stillSummary);
    }

    // Where the water above a film of a chunk can reach, without a closure: it runs for every active chunk at each
    // activation. It stops once the whole block is reached; the table saves the distances of every cell.
    private int ReachOf(int chunk)
    {
        if (ComputeEveryChunk)
        {
            return ActiveChunks.WholeBlock;
        }

        var film = _flux!.FilmUnits;
        var side = _shape.ChunkSideCells;
        var first = _shape.FirstCellOf(chunk);
        var ditched = _ditches.IsMarked(chunk);
        var reach = 0;
        for (var row = 0; row < side && reach != ActiveChunks.WholeBlock; row++)
        {
            for (var column = 0; column < side; column++)
            {
                var cell = first + (row * _shape.WidthCells) + column;
                if (_current.WaterAt(new CellIndex(cell)) > film || (ditched && IsAboveFilmInItsDitch(cell, film)))
                {
                    reach |= _cellReaches[(row * side) + column];
                }
            }
        }

        return reach;
    }

    // A ditch is narrower than its cell: less water than a film over the cell is a sheet in it that moves.
    private bool IsAboveFilmInItsDitch(int cell, int film)
    {
        var water = _current.WaterAt(new CellIndex(cell));

        return water > 0
            && _ditches.TryGet(new CellIndex(cell), out var ditch)
            && DitchLevel.Surface(_bed[cell], water, ditch) - ditch.Floor > film;
    }

    private void StillChunk(int chunk)
    {
        _shape.ForEachCellOf(chunk, _stillCell);
        _summarizer.Still(chunk, _current);
    }

    // An inactive chunk keeps its films, the same in both states, with its faces still: computing it would move
    // nothing, so skipping it changes nothing.
    private void StillCell(int cell)
    {
        _moves[cell * 2] = 0;
        _moves[(cell * 2) + 1] = 0;
        _current.StillCell(cell, _current);
        _next.StillCell(cell, _current);
        if (_channels.Count > 0)
        {
            StillChannel(new FaceIndex(cell * 2));
            StillChannel(new FaceIndex((cell * 2) + 1));
        }
    }

    private void StillChannel(FaceIndex face)
    {
        if (!_channels.ContainsKey(face.Value))
        {
            return;
        }

        _current.SetChannelFlow(face, 0);
        _current.SetChannelRemainder(face, 0);
        _next.SetChannelFlow(face, 0);
        _next.SetChannelRemainder(face, 0);
    }

    private void MoveChunk(int position) => _faces.MoveChunk(_active[position], _flux!, _current, _next);

    // The cells of a chunk visited here rather than through a delegate per cell: the hot loop (D90).
    private void ApplyChunk(int chunk)
    {
        var side = _shape.ChunkSideCells;
        var width = _shape.WidthCells;
        var first = _shape.FirstCellOf(chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                ApplyMoves(first + (row * width) + column);
            }
        }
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
        _summaries[_step] = new WaterChunkSummary(_step, _summarizer.Summarize(_active, _current))
        {
            ServedWithdrawals = Array.AsReadOnly(_served!.Withdrawals),
            ServedTransfers = Array.AsReadOnly(_served.Transfers),
            RiverInflowUnits = _input!.RiverInflows.Sum(inflow => (long)inflow.Units),
            OutflowUnits = _outflow,
        };
        if (_requestedSheet == _step)
        {
            CaptureSheet();
        }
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
