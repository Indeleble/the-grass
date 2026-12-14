using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;

namespace TheGrass.Presentation.Time;

/// <summary>The time of a hosted game, driven once per frame (herramientas 007).</summary>
public sealed class GameClock : IDisposable
{
    public GameClock(StepClock steps, IDisposable runner, Action closeRenderThread) => throw new NotImplementedException();

    public void Resume() => throw new NotImplementedException();

    public void Pause() => throw new NotImplementedException();

    public void ChooseSpeed(int speed) => throw new NotImplementedException();

    public IReadOnlyList<StepResult> Frame() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
