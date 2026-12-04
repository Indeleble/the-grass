using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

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
public sealed partial record ProcessDescriptor
{
    /// <summary>
    /// Throws <see cref="ArgumentException"/> if <paramref name="id"/> is not <c>&lt;system&gt;.&lt;process&gt;</c>
    /// or <paramref name="phase"/> is not one of the phases.
    /// </summary>
    public ProcessDescriptor(
        string id,
        StepPhase phase,
        Cadence cadence,
        IReadOnlyList<string> after,
        IReadOnlyList<string> before,
        Anchor anchor = Anchor.None)
    {
        if (!IdForm().IsMatch(id))
        {
            throw new ArgumentException($"Process id '{id}' is not of the form <system>.<process>.", nameof(id));
        }

        if (!Enum.IsDefined(phase))
        {
            throw new ArgumentException($"Process '{id}' declares {(byte)phase}, which is not a phase.", nameof(phase));
        }

        Id = id;
        Phase = phase;
        Cadence = cadence;
        After = after;
        Before = before;
        Anchor = anchor;
    }

    public string Id { get; }

    public StepPhase Phase { get; }

    public Cadence Cadence { get; }

    public IReadOnlyList<string> After { get; }

    public IReadOnlyList<string> Before { get; }

    public Anchor Anchor { get; }

    // Stable text ids, written like roll purposes: lowercase ASCII and '_' (ADR-0005, ADR-0007).
    // \z, because $ accepts a final newline.
    [GeneratedRegex(@"\A[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdForm();
}
