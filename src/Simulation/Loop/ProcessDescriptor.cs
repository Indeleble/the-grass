using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Loop;

/// <summary>The phases of a step, in the order they run (partida/tiempo, rule 12). Zero is not a phase.</summary>
public enum StepPhase : byte
{
    Commands = 1,
    PerStep = 2,
    Daily = 3,
    Subscribers = 4,
    ClockAndClimate = 5,
    Alerts = 6,
}

/// <summary>On which steps a process runs.</summary>
public enum Cadence : byte
{
    EveryStep,
    DayClose,
    DeferredDayClose,
}

/// <summary>Pins a process to one end of its phase.</summary>
public enum Anchor : byte
{
    None,
    First,
    Last,
}

/// <summary>What a process declares about itself so that it can be ordered (ADR-0002 D4).</summary>
public sealed record ProcessDescriptor
{
    public ProcessDescriptor(
        string id,
        StepPhase phase,
        Cadence cadence,
        IReadOnlyList<string> after,
        IReadOnlyList<string> before,
        Anchor anchor = Anchor.None) => throw new NotImplementedException();

    public string Id { get; }

    public StepPhase Phase { get; }

    public Cadence Cadence { get; }

    public IReadOnlyList<string> After { get; }

    public IReadOnlyList<string> Before { get; }

    public Anchor Anchor { get; }
}
