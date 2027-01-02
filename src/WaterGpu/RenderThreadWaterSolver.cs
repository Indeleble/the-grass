using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>What a solver gives to whoever queues its steps (hydrology 046b).</summary>
internal interface ISplitWaterSolver : IWaterSolver
{
    /// <summary>A load that drops the step half way and takes the bed of the steps never begun: the terrain keeps
    /// their edits (TD-489). A rejected one changes nothing, as <see cref="IWaterSolver.Load"/>.</summary>
    /// <param name="edits">One per cell, in cell order.</param>
    void LoadDropping(WaterState state, IReadOnlyList<BedElevationEdit> edits);

    /// <summary>Throws what <see cref="IWaterSolver.BeginStep"/> would for an input it cannot take; on any thread.
    /// </summary>
    void ThrowIfRejected(WaterStepInput input);
}

/// <summary>
/// The GPU solver as a game holds it: every call that reaches it runs on the render thread and the simulation thread
/// waits for it (hydrology 029e, M1). Each call allocates its closure: a step makes a handful, against substeps of
/// the GPU.
/// </summary>
/// <remarks>
/// With split steps (hydrology 046b) a step is only queued, and the pump of the frame runs its substeps a few at a
/// time. Whoever reads the water of a queued step waits for the pump to end it; on the render thread, which would
/// wait for itself, it runs the queue there and then. Which frame runs a substep changes nothing of its result.
/// </remarks>
internal sealed class RenderThreadWaterSolver : IWaterSolver
{
    private readonly GpuRenderThread _thread;
    private readonly ISplitWaterSolver _gpu;
    private readonly bool _splitsSteps;

    // Guards what follows; a pulse tells that a step has left the queue or that the waits have to end. Only the
    // render thread takes steps off the queue.
    private readonly object _gate = new();
    // After a failure it runs no more, but stays for the load that follows: it holds edits of the bed.
    private readonly Queue<QueuedStep> _queue = new();
    private long? _lastBegun;

    // A sheet asked for a step that has not even been queued yet.
    private long? _wantedSheet;
    private Exception? _failure;

    public RenderThreadWaterSolver(GpuRenderThread thread, ISplitWaterSolver gpu, bool splitsSteps)
    {
        (_thread, _gpu, _splitsSteps) = (thread, gpu, splitsSteps);
        if (splitsSteps)
        {
            thread.Closed.ContinueWith(_ => Wake(), TaskScheduler.Default);
        }
    }

    /// <summary>Whether a step is still queued for the pump.</summary>
    public bool HasWork
    {
        get
        {
            lock (_gate)
            {
                return _failure is null && _queue.Count > 0;
            }
        }
    }

    /// <summary>A load drops the steps still queued, but for their edits of the bed: none of their substeps touches
    /// the state loaded. A rejected one leaves them queued.</summary>
    public void Load(WaterState state) => _thread.Run(() =>
    {
        if (!_splitsSteps)
        {
            _gpu.Load(state);
            return;
        }

        _gpu.LoadDropping(state, QueuedEdits());
        Drop();
    });

    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        if (!_splitsSteps)
        {
            _thread.Run(() => _gpu.BeginStep(worldStep, input, substeps));
            return;
        }

        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);
        _gpu.ThrowIfRejected(input);
        _thread.ThrowIfClosed();
        lock (_gate)
        {
            ThrowIfFailed();
            var step = new QueuedStep(worldStep, input, substeps) { WantsSheet = _wantedSheet == worldStep };
            _queue.Enqueue(step);
            _lastBegun = worldStep;
        }
    }

    /// <summary>With split steps the substeps are the pump's: none is left for the caller to run.</summary>
    public int Advance(int maxSubsteps)
    {
        if (!_splitsSteps)
        {
            return _thread.Run(() => _gpu.Advance(maxSubsteps));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSubsteps);
        lock (_gate)
        {
            ThrowIfFailed();
        }

        return 0;
    }

    /// <summary>
    /// Runs at most <paramref name="maxSubsteps"/> of the oldest queued step, which begins here if it had not. On the
    /// render thread. A failure is kept for whoever reads the water, and stops the queue.
    /// </summary>
    /// <returns>The substeps run.</returns>
#pragma warning disable CA1031 // Do not catch general exception types: it goes to the next call of the simulation.
    public int RunHead(int maxSubsteps)
    {
        QueuedStep? step;
        lock (_gate)
        {
            if (_failure is not null || !_queue.TryPeek(out step))
            {
                return 0;
            }
        }

        try
        {
            step.BeginOn(_gpu);
            var pending = _gpu.Advance(maxSubsteps);
            var ran = step.Pending - pending;
            step.Pending = pending;
            if (pending == 0)
            {
                End();
            }

            return ran;
        }
        catch (Exception failure)
        {
            Fail(failure);
            return 0;
        }
    }
#pragma warning restore CA1031

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
    {
        lock (_gate)
        {
            ThrowIfFailed();
            if (IsQueued(worldStep))
            {
                summary = null!;
                return false;
            }
        }

        var (taken, read) = _thread.Run(() => (_gpu.TryTakeSummary(worldStep, out var arrived), arrived));
        summary = read;

        return taken;
    }

    public WaterChunkSummary WaitSummary(long worldStep)
    {
        WaitWhile(() => IsQueued(worldStep));

        return _thread.Run(() => _gpu.WaitSummary(worldStep));
    }

    public void RequestSheet(long worldStep)
    {
        if (!_splitsSteps)
        {
            _thread.Run(() => _gpu.RequestSheet(worldStep));
            return;
        }

        lock (_gate)
        {
            ThrowIfFailed();

            // The GPU cannot tell: the later step may still be in the queue.
            if (worldStep < _lastBegun)
            {
                throw new InvalidOperationException(
                    $"No sheet of step {worldStep} can be taken any more: step {_lastBegun} has begun since.");
            }
        }

        _thread.Run(() => AskForSheet(worldStep));
    }

    public bool TryTakeSheet(out WaterSheet sheet)
    {
        lock (_gate)
        {
            ThrowIfFailed();
        }

        var (taken, read) = _thread.Run(() => (_gpu.TryTakeSheet(out var arrived), arrived));
        sheet = read;

        return taken;
    }

    public WaterSheet WaitSheet(long worldStep)
    {
        WaitWhile(() => IsQueued(worldStep));

        return _thread.Run(() => _gpu.WaitSheet(worldStep));
    }

    public WaterState ExportState()
    {
        WaitWhile(() => _queue.Count > 0);

        return _thread.Run(_gpu.ExportState);
    }

    public void Dispose() => _thread.Run(() =>
    {
        Drop();
        _gpu.Dispose();
    });

    // On the render thread, where no step can end between looking at the queue and asking the GPU.
    private void AskForSheet(long worldStep)
    {
        lock (_gate)
        {
            var queued = _queue.FirstOrDefault(step => step.Step == worldStep);
            if (queued is { Begun: false })
            {
                queued.WantsSheet = true;
                return;
            }

            if (queued is null && _queue.Count > 0)
            {
                _wantedSheet = worldStep;
                return;
            }
        }

        _gpu.RequestSheet(worldStep);
    }

    private void End()
    {
        lock (_gate)
        {
            _queue.Dequeue();
            Monitor.PulseAll(_gate);
        }
    }

    private void Fail(Exception failure)
    {
        lock (_gate)
        {
            _failure = failure;
            Monitor.PulseAll(_gate);
        }
    }

    private BedElevationEdit[] QueuedEdits()
    {
        lock (_gate)
        {
            return QueuedStep.EditsOf(_queue);
        }
    }

    private void Drop()
    {
        lock (_gate)
        {
            _queue.Clear();
            _failure = null;
            _lastBegun = null;
            _wantedSheet = null;
            Monitor.PulseAll(_gate);
        }
    }

    private void Wake()
    {
        lock (_gate)
        {
            Monitor.PulseAll(_gate);
        }
    }

    // With the gate held.
    private bool IsQueued(long worldStep) => _queue.TryPeek(out var oldest) && oldest.Step <= worldStep;

    /// <param name="pending">Read with the gate held.</param>
    /// <exception cref="OperationCanceledException">Closed while the pump still had to run.</exception>
    private void WaitWhile(Func<bool> pending)
    {
        var drains = _splitsSteps && RenderingServer.IsOnRenderThread();
        while (drains && HasWork)
        {
            RunHead(int.MaxValue);
        }

        lock (_gate)
        {
            while (_failure is null && pending())
            {
                _thread.ThrowIfClosed();
                Monitor.Wait(_gate);
            }

            ThrowIfFailed();
        }
    }

    // With the gate held.
    private void ThrowIfFailed()
    {
        if (_failure is not null)
        {
            throw new InvalidOperationException($"A queued step of the water failed: {_failure.Message}", _failure);
        }
    }
}

/// <summary>A step waiting for the pump, or being run by it. Only the render thread writes it once queued.</summary>
internal sealed class QueuedStep(long step, WaterStepInput input, int substeps)
{
    public long Step { get; } = step;

    public int Pending { get; set; } = substeps;

    public bool Begun { get; private set; }

    public bool WantsSheet { get; set; }

    private IReadOnlyList<BedElevationEdit> Edits => input.ElevationEdits;

    /// <summary>The last edit of each cell, in cell order. Those of a step already begun are among them: setting the
    /// same bed again is harmless.</summary>
    public static BedElevationEdit[] EditsOf(IEnumerable<QueuedStep> steps) =>
        [.. steps.SelectMany(step => step.Edits)
            .GroupBy(edit => edit.Cell.Value)
            .Select(edits => edits.Last())
            .OrderBy(edit => edit.Cell.Value)];

    /// <summary>Starts the step in the solver, the first time only.</summary>
    public void BeginOn(IWaterSolver gpu)
    {
        if (Begun)
        {
            return;
        }

        gpu.BeginStep(Step, input, Pending);
        Begun = true;
        if (WantsSheet)
        {
            gpu.RequestSheet(Step);
        }
    }
}
