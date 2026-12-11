using System;

namespace TheGrass.Presentation.Time;

/// <summary>The four states of the clock (partida/tiempo, states and transitions).</summary>
public enum TimeRunState
{
    /// <summary>The calendar has not started: the valley is settling.</summary>
    Stopped,
    Running,
    Paused,
    AutoPaused,
}

/// <summary>What a player asks of the clock. None of it is an order of the simulation.</summary>
public enum TimeAction
{
    Pause,
    Resume,

    /// <summary>The space bar: pause when running, resume when paused.</summary>
    Toggle,
    ChooseSpeed,
}

/// <param name="Action">What is asked.</param>
/// <param name="Speed">Index in 'speeds' of the speed to choose.</param>
/// <param name="At">Instant of the press on the injected clock, not that of the frame that takes it.</param>
/// <param name="FromPointer">A pointer click; keys and buttons activated by keyboard are not.</param>
/// <param name="IsRepeat">A repetition of a key held down.</param>
public readonly record struct TimeInput(
    TimeAction Action, int Speed = 0, TimeSpan At = default, bool FromPointer = false, bool IsRepeat = false);

/// <summary>The state of the clock and the chosen speed, with the transitions of the table of states.</summary>
public readonly record struct TimeControlState(TimeRunState Run, int ChosenSpeed)
{
    /// <summary>Stopped ignores everything; choosing a speed also resumes (CA-19).</summary>
    public TimeControlState Apply(TimeInput input)
    {
        if (Run == TimeRunState.Stopped)
        {
            return this;
        }

        return input.Action switch
        {
            TimeAction.Pause => this with { Run = TimeRunState.Paused },
            TimeAction.Resume => this with { Run = TimeRunState.Running },
            TimeAction.Toggle => this with { Run = Run == TimeRunState.Running ? TimeRunState.Paused : TimeRunState.Running },
            TimeAction.ChooseSpeed => new(TimeRunState.Running, input.Speed),
            _ => throw new ArgumentOutOfRangeException(nameof(input), input.Action, "Unknown action."),
        };
    }

    /// <summary>A new critical alert that does pause.</summary>
    public TimeControlState AutoPause() => Run == TimeRunState.Running ? this with { Run = TimeRunState.AutoPaused } : this;
}
