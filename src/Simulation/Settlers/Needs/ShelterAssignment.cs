using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// Who has a place in which dwelling (necesidades, rule 16). The daily step costs O(s log s + d log d) for s
/// settlers and d dwellings, and only allocates when either grows.
/// </summary>
public sealed class ShelterAssignment(IHousingPlaces housing) : IHashableState, IDeathEvents
{
    private const int NoDwelling = 0;

    // One row per settler seen: its dwelling, or none. A row is only removed when its settler dies.
    private readonly ChildTable<SettlerId, int> _dwellings = new();

    // Buffers of a run, kept so that it does not allocate. Neither state nor read between runs.
    private readonly List<SettlerId> _settlers = [];
    private readonly List<Dwelling> _free = [];

    /// <summary>After the life cycle, with the demolitions of phase 1 already published (TR-ciclo-005).</summary>
    public static ProcessDescriptor Descriptor { get; } =
        new("needs.shelter", StepPhase.Daily, Cadence.DayClose, [LifecycleDailyProcess.Descriptor.Id], []);

    public string SystemId => "settlers.needs.shelter";

    /// <summary>
    /// The daily assignment. Nobody loses a place while its dwelling offers places; each free one goes to the
    /// settler of lowest id without one, in the dwelling of lowest id.
    /// </summary>
    /// <param name="living">The living settlers, in any order.</param>
    /// <param name="dying">
    /// Those drawn to die today, out of the rest of the day (ADR-0029 D4): they keep the place they have, as they
    /// are alive until they die, but get none.
    /// </param>
    // [PREGUNTA: aplicada la recomendada — a drawn settler keeps its place until its death is applied]
    public void Run(ReadOnlySpan<SettlerId> living, IReadOnlyList<SettlerId>? dying = null)
    {
        LoadFreePlaces(housing.Dwellings);
        _settlers.Clear();
        _settlers.AddRange(living);
        _settlers.Sort(static (left, right) => left.Value.CompareTo(right.Value));

        // Those who stay take their places first, so that no newcomer is given one of them.
        foreach (var settler in _settlers)
        {
            KeepPlace(settler);
        }

        var next = 0;
        foreach (var settler in _settlers)
        {
            // The drawn are a handful a day at most, so a linear search is enough.
            if (!HasPlace(settler) && dying?.Contains(settler) != true)
            {
                Store(settler, TakeFreePlace(ref next));
            }
        }
    }

    /// <summary>
    /// A newborn takes a free place of the dwelling of its mother, or else of its father, before the next daily
    /// run gives it to anyone else (rule 16). With none free, it has no place until that run.
    /// </summary>
    // [PREGUNTA: aplicada la recomendada — with the parents in two dwellings, the mother's goes first]
    // It costs O(d + s) per birth, for d dwellings and s settlers: births are a few a day at most.
    public void PlaceNewborn(SettlerId child, SettlerId mother, SettlerId father)
    {
        var dwelling = HasFreePlace(DwellingOf(mother)) ? DwellingOf(mother) : DwellingOf(father);
        Store(child, HasFreePlace(dwelling) ? dwelling : NoDwelling);
    }

    /// <summary>Its place is free at once.</summary>
    public void SettlerDied(SettlerId settler) => _dwellings.RemoveParent(settler);

    /// <returns>The building where the settler has its place, or 0 if it has none and sleeps at the camp.</returns>
    public int DwellingOf(SettlerId settler)
    {
        var row = _dwellings.RowsOf(settler);
        return row.IsEmpty ? NoDwelling : row[0];
    }

    public bool HasPlace(SettlerId settler) => DwellingOf(settler) != NoDwelling;

    /// <returns>The «settlers without a place» of the summary: those among the living with no dwelling.</returns>
    public int CountShelterless(ReadOnlySpan<SettlerId> living)
    {
        var count = 0;
        foreach (var settler in living)
        {
            count += HasPlace(settler) ? 0 : 1;
        }

        return count;
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _dwellings);
        writer.WriteBlock<int>(_dwellings.Rows);
    }

    internal void Import(ICanonicalReader reader) =>
        SettlerRows.Read(reader, _dwellings, static from => from.ReadInt32());

    // A dwelling that is no longer published offers none.
    private bool HasFreePlace(int dwelling)
    {
        if (dwelling == NoDwelling)
        {
            return false;
        }

        var taken = 0;
        foreach (var other in _dwellings.Rows)
        {
            taken += other == dwelling ? 1 : 0;
        }

        foreach (ref readonly var published in housing.Dwellings)
        {
            if (published.BuildingId == dwelling)
            {
                return published.Places > taken;
            }
        }

        return false;
    }

    // Every place of every dwelling, by building id; each settler that keeps or takes one is subtracted.
    private void LoadFreePlaces(ReadOnlySpan<Dwelling> dwellings)
    {
        _free.Clear();
        _free.AddRange(dwellings);
        _free.Sort(static (left, right) => left.BuildingId.CompareTo(right.BuildingId));
    }

    // A settler whose dwelling is no longer published is left without one.
    private void KeepPlace(SettlerId settler)
    {
        var dwelling = DwellingOf(settler);
        if (dwelling == NoDwelling)
        {
            return;
        }

        var index = IndexOf(dwelling);
        if (index < 0)
        {
            Store(settler, NoDwelling);
            return;
        }

        ref var free = ref CollectionsMarshal.AsSpan(_free)[index];
        free = free with { Places = free.Places - 1 };
    }

    private int IndexOf(int buildingId)
    {
        var dwellings = CollectionsMarshal.AsSpan(_free);
        var low = 0;
        var high = dwellings.Length - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var found = dwellings[middle].BuildingId;
            if (found == buildingId)
            {
                return middle;
            }

            (low, high) = found < buildingId ? (middle + 1, high) : (low, middle - 1);
        }

        return -1;
    }

    // next never goes back: a dwelling found full stays full for the rest of the run.
    private int TakeFreePlace(ref int next)
    {
        var dwellings = CollectionsMarshal.AsSpan(_free);
        while (next < dwellings.Length && dwellings[next].Places <= 0)
        {
            next++;
        }

        if (next == dwellings.Length)
        {
            return NoDwelling;
        }

        dwellings[next] = dwellings[next] with { Places = dwellings[next].Places - 1 };
        return dwellings[next].BuildingId;
    }

    private void Store(SettlerId settler, int dwelling)
    {
        var row = _dwellings.RowsOf(settler);
        if (row.IsEmpty)
        {
            _dwellings.Insert(settler, 0, dwelling);
        }
        else
        {
            row[0] = dwelling;
        }
    }
}
