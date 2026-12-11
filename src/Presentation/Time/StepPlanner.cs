using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>Decides which steps run and when (ADR-0002 D8). It never writes into the simulation.</summary>
public sealed class StepPlanner
{
    // The reference speed is 1x by definition (partida/tiempo, rule 7).
    private static readonly Ratio ReferenceSpeed = new(1, 1);

    private readonly StepTiming _timing;
    private readonly int _referenceIndex;
    private bool _isStepping;

    public StepPlanner(TimeSettings settings, int worldStepSeconds)
    {
        ArgumentNullException.ThrowIfNull(settings);

        Speeds = settings.Speeds;
        WorldStepSeconds = worldStepSeconds;
        _timing = new StepTiming(settings.DayRealSeconds, new DaySlots(settings.Slots), worldStepSeconds);
        _referenceIndex = IndexOfReference(Speeds);
        Effective = Requested = new(TimeRunState.Stopped, _referenceIndex);
    }

    /// <summary>The state and speed of the steps.</summary>
    public TimeControlState Effective { get; private set; }

    /// <summary>The effective state plus what the player asked and has not taken effect yet.</summary>
    public TimeControlState Requested { get; private set; }

    public IReadOnlyList<Ratio> Speeds { get; }

    /// <summary>The speed of the last choice accepted: the one a resume goes to.</summary>
    public int ChosenSpeed => Requested.ChosenSpeed;

    /// <summary>True if what was asked still waits for the step in progress to end.</summary>
    public bool HasPendingRequest => Requested != Effective;

    /// <summary>Puts what was asked into effect without waiting: the steps in progress are late (rule 11).</summary>
    public void ApplyRequestNow()
    {
        _isStepping = false;
        Effective = Requested;
    }

    /// <summary>Real seconds of the step in progress.</summary>
    public Ratio StepDuration { get; private set; }

    /// <summary>The valley has settled: the game waits in pause.</summary>
    public void FinishSettling() => Enter(new(TimeRunState.Paused, _referenceIndex));

    /// <summary>A loaded game starts in pause, at the reference speed.</summary>
    public void Load() => Enter(new(TimeRunState.Paused, _referenceIndex));

    public void Request(TimeInput input)
    {
        if (input.Action == TimeAction.ChooseSpeed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(input.Speed, nameof(input));
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(input.Speed, Speeds.Count, nameof(input));
        }

        Requested = Requested.Apply(input);

        // A step is not split: what is asked during one waits for its end (rule 11).
        if (!_isStepping)
        {
            Effective = Requested;
        }
    }

    /// <returns>Real seconds that the step starting at that second of the day lasts.</returns>
    public Ratio BeginStep(int secondOfDay)
    {
        _isStepping = true;
        StepDuration = DurationAt(secondOfDay);
        return StepDuration;
    }

    /// <returns>What a step at that second of the day lasts at the effective speed, without starting it.</returns>
    public Ratio DurationAt(int secondOfDay) =>
        _timing.RealSecondsPerStep(secondOfDay, EffectiveSpeed);

    public int WorldStepSeconds { get; }

    /// <summary>A ceiling for the speed of the steps; the chosen speed is not touched.</summary>
    public Ratio? SpeedLimit { get; set; }

    /// <summary>The speed at which the steps run: the effective one, under the limit.</summary>
    public Ratio EffectiveSpeed
    {
        get
        {
            Ratio chosen = Speeds[Effective.ChosenSpeed];
            return SpeedLimit is { } limit && limit < chosen ? limit : chosen;
        }
    }

    /// <summary>What was asked takes effect while the step in progress goes on (a long stretch).</summary>
    public void ApplyWithinStep() => Effective = Requested;

    /// <summary>The step in progress ends: what was asked during it takes effect.</summary>
    /// <param name="pausesForAlert">The step raised a critical alert that pauses.</param>
    /// <param name="anotherInProgress">A later step has already started: requests go on waiting for it.</param>
    public void CompleteStep(bool pausesForAlert = false, bool anotherInProgress = false)
    {
        _isStepping = anotherInProgress;

        // Pause asked in the same step wins over the alert; any other request does not (states, notes).
        if (pausesForAlert && Requested.Run == TimeRunState.Running)
        {
            Requested = Requested.AutoPause();
        }

        Effective = Requested;
    }

    private void Enter(TimeControlState state)
    {
        _isStepping = false;
        Effective = Requested = state;
    }

    private static int IndexOfReference(IReadOnlyList<Ratio> speeds)
    {
        for (var i = 0; i < speeds.Count; i++)
        {
            if (speeds[i] == ReferenceSpeed)
            {
                return i;
            }
        }

        throw new ArgumentException("The speeds must include 1.", nameof(speeds));
    }
}
