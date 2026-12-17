using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Water;

/// <summary>How a return of water to the soil of a cell splits between the soil and the sheet.</summary>
public readonly record struct SoilReturn(long ToSoilUnits, long ToSheetUnits);

/// <summary>
/// The water each system has withdrawn and not yet returned (hydrology, rule 12), in units of 0.1 L, and the steps
/// still waiting to know how much they were served (ADR-0020 D7). A caller names a system by the number it was
/// registered with. Inside, in the input of a step and in a snapshot a system is its canonical number, the position
/// of its text id in ordinal order: the order of the requests, and who gets the unit left over of a split, do not
/// depend on the order of registration. Its text id is what the hash and the save write.
/// </summary>
public sealed class WaterLedger
{
    private readonly string[] _systemIds;
    private readonly int[] _canonicalNumbers;
    private readonly long[] _balances;

    // The system of every position of the withdrawals of each step not yet settled, oldest first.
    private readonly Queue<int[]> _inFlight = new();

    public WaterLedger(IReadOnlyList<string> systemIds)
    {
        ArgumentNullException.ThrowIfNull(systemIds);
        _systemIds = [.. systemIds.Order(StringComparer.Ordinal)];
        if (_systemIds.Distinct(StringComparer.Ordinal).Count() != _systemIds.Length)
        {
            throw new ArgumentException("Two systems share a text id.", nameof(systemIds));
        }

        _canonicalNumbers = [.. systemIds.Select(id => Array.IndexOf(_systemIds, id))];
        _balances = new long[_systemIds.Length];
    }

    /// <summary>The text id of each system, at the position of its canonical number.</summary>
    internal IReadOnlyList<string> SystemIds => Array.AsReadOnly(_systemIds);

    /// <summary>What a return to the soil fills of the gap of the cell, and what is left for its sheet.</summary>
    public static SoilReturn SplitSoilReturn(long soilUnits, long soilCapacityUnits, long returnedUnits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(returnedUnits);
        var toSoil = Math.Min(Math.Max(0, soilCapacityUnits - soilUnits), returnedUnits);

        return new SoilReturn(toSoil, returnedUnits - toSoil);
    }

    public long BalanceOf(int system) => _balances[_canonicalNumbers[system]];

    /// <summary>How much of a return the system may make; it leaves its balance.</summary>
    public long Grant(int system, long requestedUnits) => GrantCanonical(_canonicalNumbers[system], requestedUnits);

    internal long GrantCanonical(int canonicalNumber, long requestedUnits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(requestedUnits);
        var granted = Math.Min(_balances[canonicalNumber], requestedUnits);
        _balances[canonicalNumber] -= granted;

        return granted;
    }

    internal int CanonicalNumberOf(int system) =>
        (uint)system < (uint)_canonicalNumbers.Length
            ? _canonicalNumbers[system]
            : throw new ArgumentException($"System {system} asks for water and has no text id.", nameof(system));

    internal void ThrowIfUnknown(IReadOnlyList<WaterWithdrawal> withdrawals)
    {
        foreach (var take in withdrawals)
        {
            if ((uint)take.System >= (uint)_systemIds.Length)
            {
                throw new ArgumentException(
                    $"System {take.System} withdraws water and has no text id.", nameof(withdrawals));
            }
        }
    }

    /// <summary>A step has begun with these withdrawals: what it serves is not known yet.</summary>
    internal void Await(IReadOnlyList<WaterWithdrawal> withdrawals) =>
        _inFlight.Enqueue([.. withdrawals.Select(take => take.System)]);

    /// <summary>The oldest step waiting is answered: each system gains what its positions were served.</summary>
    internal void Settle(IReadOnlyList<int> served)
    {
        var systems = _inFlight.Dequeue();
        if (systems.Length != served.Count)
        {
            throw new InvalidOperationException(
                $"A step with {systems.Length} withdrawals was answered with {served.Count} served amounts.");
        }

        for (var i = 0; i < systems.Length; i++)
        {
            _balances[systems[i]] += served[i];
        }
    }

    internal void ThrowIfCannotContinueFrom(WaterSnapshot snapshot)
    {
        var balances = snapshot.RetiredBalances;
        if (balances.Count != 0 && (balances.Count != _systemIds.Length || balances.Any(units => units < 0)))
        {
            throw new ArgumentException("The balances are not one per system, none negative.", nameof(snapshot));
        }

        var waiting = WaitingIn(snapshot);
        if (waiting.Count != snapshot.PendingSummaries.Count
            || waiting.Where((systems, i) => systems.Count != snapshot.PendingSummaries[i].ServedWithdrawals.Count).Any()
            || waiting.Any(systems => systems.Any(system => (uint)system >= (uint)_systemIds.Length)))
        {
            throw new ArgumentException(
                "The systems waiting do not match the withdrawals of the pending summaries.", nameof(snapshot));
        }
    }

    internal void Load(WaterSnapshot snapshot)
    {
        Array.Clear(_balances);
        for (var system = 0; system < snapshot.RetiredBalances.Count; system++)
        {
            _balances[system] = snapshot.RetiredBalances[system];
        }

        _inFlight.Clear();
        foreach (var systems in WaitingIn(snapshot))
        {
            _inFlight.Enqueue([.. systems]);
        }
    }

    internal WaterSnapshot AddTo(WaterSnapshot snapshot) => snapshot with
    {
        RetiredBalances = Array.AsReadOnly(_balances.ToArray()),
        PendingWithdrawalSystems = _inFlight.Select(IReadOnlyList<int> (systems) => Array.AsReadOnly(systems)).ToArray(),
    };

    // A snapshot that says nothing of who waits comes from a game where nobody has asked for water.
    private static IReadOnlyList<IReadOnlyList<int>> WaitingIn(WaterSnapshot snapshot) =>
        snapshot.PendingWithdrawalSystems.Count > 0
            ? snapshot.PendingWithdrawalSystems
            : Enumerable.Repeat<IReadOnlyList<int>>([], snapshot.PendingSummaries.Count).ToArray();
}
