namespace TheGrass.Simulation.Preview;

/// <summary>
/// The 64-bit hash of what a player saw of a plan: its command carries it and the owner rejects the whole
/// command if its own evaluation gives another one (ADR-0003 D7). The default value is the missing fingerprint.
/// </summary>
public readonly record struct PlanFingerprint
{
    public PlanFingerprint(ulong value)
    {
        Value = value;
        IsValid = true;
    }

    public ulong Value { get; }

    /// <summary>False only for the default value, whatever hash the others hold.</summary>
    public bool IsValid { get; }

    /// <summary>
    /// The comparison that confirms a plan. Unlike equality, it is false for two missing fingerprints, so that a
    /// command without one is never applied by accident.
    /// </summary>
    public bool Matches(PlanFingerprint other) => IsValid && other.IsValid && Value == other.Value;
}
