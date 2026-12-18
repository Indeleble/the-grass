using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The time of a hosted game, driven once per frame by the main thread (herramientas 007). The main thread is the
/// render thread, which a step of the water on the GPU waits for (TD-484, D91): this never waits for a step, and on
/// release it lets every wait for the render thread end before it waits for the runner.
/// </summary>
public sealed class GameClock : IDisposable
{
    private readonly StepClock _steps;
    private readonly IDisposable _runner;
    private readonly Action _closeRenderThread;

    // Asked between two frames; the next frame takes them, in order.
    private readonly List<TimeInput> _asked = [];
    private bool _isDisposed;

    /// <param name="steps">The clock of steps over the runner of the game.</param>
    /// <param name="runner">What owns the thread of the runner: released after the render thread is closed.</param>
    /// <param name="closeRenderThread">Ends every wait of a step for the render thread.</param>
    public GameClock(StepClock steps, IDisposable runner, Action closeRenderThread)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(closeRenderThread);

        _steps = steps;
        _runner = runner;
        _closeRenderThread = closeRenderThread;
    }

    /// <summary>What the clock on screen shows, as of the last frame.</summary>
    public ClockReadout Readout => _steps.Readout;

    public void Resume() => _asked.Add(new TimeInput(TimeAction.Resume));

    public void Pause() => _asked.Add(new TimeInput(TimeAction.Pause));

    /// <summary>Queued as a toggle, not decided now: the frame that takes it knows whether the game runs (herramientas 026).</summary>
    public void Toggle() => _asked.Add(new TimeInput(TimeAction.Toggle));

    /// <param name="speed">Index in 'speeds'; choosing a speed also resumes.</param>
    public void ChooseSpeed(int speed) => _asked.Add(new TimeInput(TimeAction.ChooseSpeed, speed));

    /// <summary>One frame: it authorizes the steps due and publishes those ended, and never waits for one.</summary>
    /// <returns>The results published in this frame, in step order.</returns>
    public IReadOnlyList<StepResult> Frame()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        var asked = _asked.ToArray();
        _asked.Clear();
        return _steps.Frame(asked);
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _closeRenderThread();
        _runner.Dispose();
    }
}
