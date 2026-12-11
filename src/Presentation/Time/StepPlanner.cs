using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>Decides which steps run and when (ADR-0002 D8). It never writes into the simulation.</summary>
public sealed class StepPlanner
{
    public StepPlanner(TimeSettings settings, int worldStepSeconds) => throw new NotImplementedException();

    /// <summary>The state and speed of the steps.</summary>
    public TimeControlState Effective => throw new NotImplementedException();

    /// <summary>The effective state plus what the player asked and has not taken effect yet.</summary>
    public TimeControlState Requested => throw new NotImplementedException();

    public IReadOnlyList<Ratio> Speeds => throw new NotImplementedException();

    /// <summary>Real seconds of the step in progress.</summary>
    public Ratio StepDuration => throw new NotImplementedException();

    /// <summary>The valley has settled: the game waits in pause.</summary>
    public void FinishSettling() => throw new NotImplementedException();

    /// <summary>A loaded game starts in pause, at the reference speed.</summary>
    public void Load() => throw new NotImplementedException();

    public void Request(TimeInput input) => throw new NotImplementedException();

    /// <returns>Real seconds that the step starting at that second of the day lasts.</returns>
    public Ratio BeginStep(int secondOfDay) => throw new NotImplementedException();

    /// <summary>The step in progress ends: what was asked during it takes effect.</summary>
    public void CompleteStep(bool pausesForAlert = false) => throw new NotImplementedException();
}
