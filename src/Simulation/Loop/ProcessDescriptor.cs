using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Simulation.Randomness;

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
    /// Throws <see cref="ArgumentException"/> if <paramref name="id"/> is not <c>&lt;system&gt;.&lt;process&gt;</c>,
    /// a value is outside its enum or <paramref name="phase"/> does not run <paramref name="cadence"/>.
    /// The edge lists are copied.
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

        RejectUndefined(id, phase, "a phase", nameof(phase));
        RejectUndefined(id, cadence, "a cadence", nameof(cadence));
        RejectUndefined(id, anchor, "an anchor", nameof(anchor));
        RejectCadenceNotRunBy(id, phase, cadence);
        Id = id;
        Phase = phase;
        Cadence = cadence;
        After = Copy(after);
        Before = Copy(before);
        Anchor = anchor;
    }

    public string Id { get; }

    public StepPhase Phase { get; }

    public Cadence Cadence { get; }

    public IReadOnlyList<string> After { get; }

    public IReadOnlyList<string> Before { get; }

    public Anchor Anchor { get; }

    /// <summary>Compares the content of the edge lists, in the order declared.</summary>
    public bool Equals(ProcessDescriptor? other) =>
        other is not null
        && string.Equals(Id, other.Id, StringComparison.Ordinal)
        && Phase == other.Phase
        && Cadence == other.Cadence
        && Anchor == other.Anchor
        && After.SequenceEqual(other.After, StringComparer.Ordinal)
        && Before.SequenceEqual(other.Before, StringComparer.Ordinal);

    // The id alone is enough: equal descriptors share it. Hashed with the stable hash, because the
    // hashes of the runtime change from one process to the next.
    public override int GetHashCode() => StableHash.OfText(Id).GetHashCode();

    private static ReadOnlyCollection<string> Copy(IReadOnlyList<string> ids) => Array.AsReadOnly(ids.ToArray());

    private static void RejectUndefined<TEnum>(string id, TEnum value, string kind, string parameter)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentException($"Process '{id}' declares {value:D}, which is not {kind}.", parameter);
        }
    }

    private static void RejectCadenceNotRunBy(string id, StepPhase phase, Cadence cadence)
    {
        if (!Runs(phase, cadence))
        {
            throw new ArgumentException(
                $"Process '{id}' declares cadence {cadence}, which phase {phase} does not run.", nameof(cadence));
        }
    }

    // The table of ADR-0002 D2, D4 and D5: only phase 3 defers, only phases 3 and 5 act on the day close.
    private static bool Runs(StepPhase phase, Cadence cadence) => phase switch
    {
        StepPhase.Daily => cadence is Cadence.DayClose or Cadence.DeferredDayClose,
        StepPhase.ClockAndClimate => cadence is Cadence.EveryStep or Cadence.DayClose,
        _ => cadence is Cadence.EveryStep,
    };

    // Stable text ids, written like roll purposes: lowercase ASCII and '_' (ADR-0005, ADR-0007).
    // \z, because $ accepts a final newline.
    [GeneratedRegex(@"\A[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdForm();
}
