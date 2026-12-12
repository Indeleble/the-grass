using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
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
    private readonly Queue<Action<Exception?>> _betweenSteps = [];

    private long _authorized;

    // The last step the thread has taken, finished or not.
    private long _started;
    private int _hashRequests;
    private bool _isBusy;

    // Busy with an action asked for, not with a step.
    private bool _isServing;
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
                // The action being served may ask too: it is between two steps and would wait for itself.
                while (_isBusy && !(_isServing && Thread.CurrentThread == _thread))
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

    /// <summary>
    /// The thread takes the actions asked for before its next step, also in a pause or held by an alert. Throws
    /// <see cref="InvalidOperationException"/> if asked from that thread, which would wait for itself, and
    /// <see cref="ObjectDisposedException"/> if the runner is closed before the action is taken.
    /// </summary>
    public T RunBetweenSteps<T>(Func<T> action)
    {
        if (Thread.CurrentThread == _thread)
        {
            throw new InvalidOperationException("The simulation thread cannot ask to run between its own steps.");
        }

        var request = new Request<T>(action, _gate);
        lock (_gate)
        {
            ThrowIfClosed();
            ThrowIfFailed();
            _betweenSteps.Enqueue(request.Serve);
            Monitor.PulseAll(_gate);
            while (!request.IsServed)
            {
                Monitor.Wait(_gate);
            }
        }

        return request.Outcome();
    }

    /// <summary>The actions waiting for the simulation thread to take them.</summary>
    internal int PendingBetweenSteps
    {
        get
        {
            lock (_gate)
            {
                return _betweenSteps.Count;
            }
        }
    }

    /// <summary>Lets the step or the action in progress end, refuses the pending ones and stops the thread.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isClosed)
            {
                return;
            }

            _isClosed = true;
            while (_betweenSteps.TryDequeue(out var serve))
            {
                serve(new ObjectDisposedException(nameof(ThreadedSimulationRunner)));
            }

            Monitor.PulseAll(_gate);
        }

        _thread.Join();
    }

    /// <summary>Blocks until the thread has nothing left that it may run.</summary>
    internal void WaitUntilIdle()
    {
        lock (_gate)
        {
            while (_isBusy || CanStep || _betweenSteps.Count > 0)
            {
                Monitor.Wait(_gate);
            }
        }
    }

    private void RunUntilClosed()
    {
        while (TryTakeWork(out var serve, out var refusal))
        {
            if (serve is null)
            {
                RunStartedStep();
            }
            else
            {
                serve(refusal);
                lock (_gate)
                {
                    EndWork();
                }
            }
        }
    }

    // A pending action goes before the next step; with none, serve is null and a step has been started.
    private bool TryTakeWork(out Action<Exception?>? serve, out Exception? refusal)
    {
        lock (_gate)
        {
            while (!_isClosed && !CanStep && _betweenSteps.Count == 0)
            {
                Monitor.Wait(_gate);
            }

            serve = null;
            refusal = null;
            if (_isClosed)
            {
                return false;
            }

            _isBusy = true;
            if (_betweenSteps.TryDequeue(out serve))
            {
                _isServing = true;
                refusal = _failure is null ? null : StepFailure(_failure);
            }
            else
            {
                _started++;
            }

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

                EndWork();
            }
        }
        catch (Exception failure)
        {
            lock (_gate)
            {
                _failure = failure;
                EndWork();
            }
        }
    }

    // The gate is held.
    private void EndWork()
    {
        _isBusy = false;
        _isServing = false;
        Monitor.PulseAll(_gate);
    }

    private static InvalidOperationException StepFailure(Exception failure) =>
        new("The simulation thread stopped: a step failed.", failure);

    private void ThrowIfClosed() => ObjectDisposedException.ThrowIf(_isClosed, this);

    private void ThrowIfFailed()
    {
        if (_failure is not null)
        {
            throw StepFailure(_failure);
        }
    }

    // One action asked for and what came of it. IsServed is written and read under the gate.
    private sealed class Request<T>(Func<T> action, object gate)
    {
        private T? _result;
        private Exception? _failure;

        public bool IsServed { get; private set; }

        // A refusal answers the request without running it.
        [SuppressMessage(
            "Design",
            "CA1031:Do not catch general exception types",
            Justification = "It is thrown again to the thread that asked (ADR-0029 D9).")]
        public void Serve(Exception? refusal)
        {
            _failure = refusal;
            if (refusal is null)
            {
                try
                {
                    _result = action();
                }
                catch (Exception thrown)
                {
                    _failure = thrown;
                }
            }

            lock (gate)
            {
                IsServed = true;
                Monitor.PulseAll(gate);
            }
        }

        public T Outcome()
        {
            if (_failure is not null)
            {
                ExceptionDispatchInfo.Throw(_failure);
            }

            return _result!;
        }
    }
}
