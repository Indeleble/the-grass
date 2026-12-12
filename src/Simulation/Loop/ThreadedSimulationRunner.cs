using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// Runs the authorized steps one after another on a thread of its own (ADR-0002 D7). It stops after a step with a
/// new critical alert until the host has taken that result (D8), and for good if a step throws: from then on
/// <see cref="Authorize"/>, <see cref="HashState"/> and, once the results are taken, <see cref="TryTakeResult"/>
/// throw <see cref="InvalidOperationException"/> with that failure inside.
/// </summary>
public sealed class ThreadedSimulationRunner : ISimulationRunner, IDisposable
{
    private readonly ISteppedWorld _world;
    private readonly Thread _thread;

    // Guards every field below; a pulse tells that one of them changed.
    private readonly object _gate = new();
    private readonly Queue<StepResult> _results = [];
    private readonly Queue<Action> _betweenSteps = [];

    private long _authorized;

    // The last step the thread has taken, finished or not.
    private long _started;
    private int _hashRequests;
    private bool _isStepping;
    private bool _isHeldByAlert;
    private bool _isClosed;
    private Exception? _failure;

    public ThreadedSimulationRunner(SimulationWorld world)
        : this((ISteppedWorld)world)
    {
    }

    internal ThreadedSimulationRunner(ISteppedWorld world)
    {
        _world = world;
        _authorized = _started = world.StepCount;
        _thread = new Thread(RunUntilClosed) { IsBackground = true, Name = "simulation" };
        _thread.Start();
    }

    private bool CanStep =>
        _failure is null && !_isHeldByAlert && _hashRequests == 0 && _started < _authorized;

    public void Authorize(long upToStep)
    {
        lock (_gate)
        {
            ThrowIfClosed();
            ThrowIfFailed();

            // Given before the host knew about the alert, so it does not resume the world.
            if (_isHeldByAlert || upToStep <= _authorized)
            {
                return;
            }

            _authorized = upToStep;
            Monitor.PulseAll(_gate);
        }
    }

    public void RevokeNotStarted()
    {
        lock (_gate)
        {
            ThrowIfClosed();
            _authorized = _started;
            Monitor.PulseAll(_gate);
        }
    }

    public bool TryTakeResult(out StepResult result)
    {
        lock (_gate)
        {
            ThrowIfClosed();
            if (!_results.TryDequeue(out result))
            {
                ThrowIfFailed();
                return false;
            }

            if (result.HasNewCriticalAlert)
            {
                _isHeldByAlert = false;
                Monitor.PulseAll(_gate);
            }

            return true;
        }
    }

    /// <summary>Waits for the step in progress, if any, and keeps the next one from starting meanwhile.</summary>
    public ulong HashState()
    {
        lock (_gate)
        {
            ThrowIfClosed();
            _hashRequests++;
            try
            {
                while (_isStepping)
                {
                    Monitor.Wait(_gate);
                }

                ThrowIfFailed();
                return _world.ComputeHash().Total;
            }
            finally
            {
                _hashRequests--;
                Monitor.PulseAll(_gate);
            }
        }
    }

    public T RunBetweenSteps<T>(Func<T> action) => throw new NotImplementedException();

    /// <summary>The actions waiting for the simulation thread to take them.</summary>
    internal int PendingBetweenSteps => _betweenSteps.Count;

    /// <summary>Lets the step in progress end and stops the thread.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isClosed)
            {
                return;
            }

            _isClosed = true;
            Monitor.PulseAll(_gate);
        }

        _thread.Join();
    }

    /// <summary>Blocks until the thread has nothing left that it may run.</summary>
    internal void WaitUntilIdle()
    {
        lock (_gate)
        {
            while (_isStepping || CanStep)
            {
                Monitor.Wait(_gate);
            }
        }
    }

    private void RunUntilClosed()
    {
        while (TryStartStep())
        {
            RunStartedStep();
        }
    }

    private bool TryStartStep()
    {
        lock (_gate)
        {
            while (!_isClosed && !CanStep)
            {
                Monitor.Wait(_gate);
            }

            if (_isClosed)
            {
                return false;
            }

            _isStepping = true;
            _started++;
            return true;
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Left alone it would end the process; it is kept and thrown to the host (ADR-0002 D7).")]
    private void RunStartedStep()
    {
        try
        {
            var result = _world.RunStep();
            lock (_gate)
            {
                _results.Enqueue(result);
                _isHeldByAlert = result.HasNewCriticalAlert;
                if (_isHeldByAlert)
                {
                    _authorized = _started;
                }

                EndStep();
            }
        }
        catch (Exception failure)
        {
            lock (_gate)
            {
                _failure = failure;
                EndStep();
            }
        }
    }

    // The gate is held.
    private void EndStep()
    {
        _isStepping = false;
        Monitor.PulseAll(_gate);
    }

    private void ThrowIfClosed() => ObjectDisposedException.ThrowIf(_isClosed, this);

    private void ThrowIfFailed()
    {
        if (_failure is not null)
        {
            throw new InvalidOperationException("The simulation thread stopped: a step failed.", _failure);
        }
    }
}
