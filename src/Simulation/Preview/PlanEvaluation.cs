using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Preview;

/// <summary>What a part of a plan allows. A buildable part with a reason is one with a warning.</summary>
public enum PlanPartClass : byte
{
    Buildable = 0,
    Adjusted = 1,
    NotBuildable = 2,
}

/// <summary>A stable text code and the numbers the presentation puts in its message.</summary>
public sealed class PlanReason
{
    public PlanReason(string code, params int[] parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        Parameters = [.. parameters];
    }

    public string Code { get; }

    public ImmutableArray<int> Parameters { get; }
}

/// <summary>One part of a plan, with the structural reasons of its class.</summary>
public sealed class PlanPart
{
    internal PlanPart(PlanPartClass partClass, ImmutableArray<PlanReason> reasons)
    {
        Class = partClass;
        Reasons = reasons;

        // Sorted, so that the order in which an evaluator checks its rules does not change the fingerprint.
        SortedCodes = ImmutableArray.CreateRange(reasons, reason => reason.Code).Sort(StringComparer.Ordinal);
    }

    public PlanPartClass Class { get; }

    public ImmutableArray<PlanReason> Reasons { get; }

    internal ImmutableArray<string> SortedCodes { get; }
}

/// <summary>How much of an item, work included, the plan needs, in the base unit of that item.</summary>
public readonly record struct PlanCost(string ItemId, long Amount);

/// <summary>
/// What an evaluator says about a plan. Parts and costs are structural and make the fingerprint; notes tell how
/// things are today (water, stock) and never do (ADR-0016 D8).
/// </summary>
public sealed class PlanEvaluation
{
    // Technical value: the version of the canonical form of the fingerprint. A change of what is written, or of
    // what of it is compared, raises it.
    private const int FingerprintVersion = 1;

    // Scratch of each thread: previews are computed off the main one, and a fingerprint leaves no garbage.
    [ThreadStatic]
    private static CanonicalWriter? s_writer;

    private readonly List<PlanPart> _parts = [];
    private readonly List<PlanReason> _notes = [];

    // A sorted list, unlike a sorted dictionary, is walked by index without allocating.
    private readonly SortedList<string, Total> _costs = new(StringComparer.Ordinal);

    /// <summary>In the order of the plan.</summary>
    public IReadOnlyList<PlanPart> Parts => _parts.AsReadOnly();

    public IReadOnlyList<PlanReason> Notes => _notes.AsReadOnly();

    /// <summary>One total per item, in ordinal order of their ids.</summary>
    public IReadOnlyList<PlanCost> Costs => _costs.Select(cost => new PlanCost(cost.Key, cost.Value.Amount)).ToList();

    /// <summary>What the command of the plan carries so that its owner can tell the result changed
    /// (ADR-0016 D7); missing for a plan with no such check. It is not part of <see cref="Fingerprint"/>, which
    /// only compares two previews.</summary>
    public PlanFingerprint OrderFingerprint { get; set; }

    public void AddPart(PlanPartClass partClass, params PlanReason[] reasons) =>
        _parts.Add(new PlanPart(partClass, [.. reasons]));

    public void AddNote(PlanReason note) => _notes.Add(note);

    /// <summary>Adds to the total of the item; adding nothing leaves no trace.</summary>
    /// <param name="notCompared">The part of the amount that depends on how things are today: it is shown, and
    /// <see cref="Fingerprint"/> leaves it out.</param>
    public void AddCost(string itemId, long amount, long notCompared = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(notCompared);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(notCompared, amount);
        if (amount > 0)
        {
            var total = _costs.GetValueOrDefault(itemId);
            _costs[itemId] = new(checked(total.Amount + amount), total.NotCompared + notCompared);
        }
    }

    /// <summary>The hash of the structural part, with the writer and function of the state (ADR-0002 D11).</summary>
    public PlanFingerprint Fingerprint()
    {
        var writer = s_writer ??= new CanonicalWriter();
        writer.Reset();
        writer.Write(FingerprintVersion);
        WriteParts(writer);
        WriteCosts(writer);
        return new PlanFingerprint(writer.ComputeHash());
    }

    private void WriteParts(CanonicalWriter writer)
    {
        writer.WriteCount(_parts.Count);
        foreach (var part in _parts)
        {
            writer.Write((byte)part.Class);
            writer.WriteCount(part.SortedCodes.Length);
            foreach (var code in part.SortedCodes)
            {
                writer.Write(code);
            }
        }
    }

    private void WriteCosts(CanonicalWriter writer)
    {
        writer.WriteCount(_costs.Count);
        for (var i = 0; i < _costs.Count; i++)
        {
            var total = _costs.GetValueAtIndex(i);
            writer.Write(_costs.GetKeyAtIndex(i));
            writer.Write(total.Amount - total.NotCompared);
        }
    }

    /// <summary>The total of an item, and what of it is shown but left out of the fingerprint.</summary>
    private readonly record struct Total(long Amount, long NotCompared);
}
