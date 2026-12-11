using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The section of the life cycle in a save (ciclo-de-vida, rule 1 and requirement 19; ADR-0012 D1): it is the one
/// to register for hashing and saving, in place of the two tables it covers.
/// </summary>
public sealed class LifecycleSavableState : ISavableState
{
    private const int CurrentVersion = 1;

    private readonly SettlerTable _settlers;
    private readonly PregnancyTable _pregnancies;
    private readonly SettlerNames _names;

    // Names of the save that the loaded data no longer has. They are never drawn for a new settler: a reference
    // to one points past the end of its list.
    private readonly Dictionary<NameList, List<string>> _kept = new()
    {
        [NameList.Female] = [],
        [NameList.Male] = [],
        [NameList.Neutral] = [],
    };

    public LifecycleSavableState(SettlerTable settlers, PregnancyTable pregnancies, SettlerNames names)
    {
        ArgumentNullException.ThrowIfNull(settlers);
        ArgumentNullException.ThrowIfNull(pregnancies);
        ArgumentNullException.ThrowIfNull(names);
        _settlers = settlers;
        _pregnancies = pregnancies;
        _names = names;
    }

    public string SystemId => _settlers.SystemId;

    public int StateVersion => CurrentVersion;

    /// <summary>The given name behind a reference, also one the loaded data no longer has.</summary>
    public string NameOf(NameRef name)
    {
        var list = ListOf(name.List);
        return name.Index < list.Count ? list[name.Index] : _kept[name.List][name.Index - list.Count];
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        LifecycleStateCodec.Write(writer, Rows(), NameOf);
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);
        var live = Rows();
        var copy = new LifecycleRows(
            arena.Copy(live.Sheets.Span), arena.Copy(live.Pregnancies.Span), arena.Copy(live.LastBirths.Span));

        // The data lists never change and the kept names only do in a load, which builds a new world.
        return new Snapshot(copy, NameOf);
    }

    /// <summary>Only on a system just built: a load never merges into a game.</summary>
    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(context);
        this.ThrowIfUnreadable(savedStateVersion, CurrentVersion);
        if (_settlers.Count > 0)
        {
            throw new InvalidOperationException("The life cycle can only be loaded into an empty world.");
        }

        Apply(LifecycleStateCodec.Read(reader, context));
    }

    public void RebuildDerived(ILoadContext context) => _settlers.RebuildLivingIds();

    private void Apply(SavedLifecycle saved)
    {
        foreach (var (sheet, name) in saved.Sheets)
        {
            var id = _settlers.Add(new NewSettler(
                sheet.Sex, sheet.Orientation, ReferenceTo(sheet.Name.List, name), sheet.BirthCounter,
                sheet.Mother, sheet.Father));
            _settlers.SetPartner(id, sheet.Partner);
            if (sheet.State == LifecycleState.Deceased)
            {
                _settlers.MarkDeceased(id, sheet.Death);
            }
        }

        // The births first: recording one ends the pregnancy of that mother.
        foreach (var birth in saved.LastBirths)
        {
            _pregnancies.RecordBirth(birth.Mother, birth.Counter);
        }

        foreach (var row in saved.Pregnancies)
        {
            _pregnancies.Start(row.Mother, row.Pregnancy);
        }
    }

    private NameRef ReferenceTo(NameList list, string name)
    {
        var current = ListOf(list);
        for (var i = 0; i < current.Count; i++)
        {
            if (string.Equals(current[i], name, StringComparison.Ordinal))
            {
                return new NameRef(list, i);
            }
        }

        var kept = _kept[list];
        var at = kept.IndexOf(name);
        if (at < 0)
        {
            at = kept.Count;
            kept.Add(name);
        }

        return new NameRef(list, current.Count + at);
    }

    private IReadOnlyList<string> ListOf(NameList list) => list switch
    {
        NameList.Female => _names.Female,
        NameList.Male => _names.Male,
        _ => _names.Neutral,
    };

    private LifecycleRows Rows()
    {
        var sheets = new SettlerRecord[_settlers.Count];
        var pregnancies = new List<PregnancyRow>();
        var lastBirths = new List<LastBirthRow>();

        // Sheets are never removed, so the ids run from 1 to Count.
        for (var i = 0; i < sheets.Length; i++)
        {
            var id = new SettlerId(i + 1);
            sheets[i] = _settlers.Get(id);
            if (_pregnancies.TryGet(id, out var pregnancy))
            {
                pregnancies.Add(new PregnancyRow(id, pregnancy));
            }

            if (_pregnancies.TryGetLastBirth(id, out var counter))
            {
                lastBirths.Add(new LastBirthRow(id, counter));
            }
        }

        return new LifecycleRows(sheets, pregnancies.ToArray(), lastBirths.ToArray());
    }

    private sealed class Snapshot(LifecycleRows rows, Func<NameRef, string> nameOf) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => LifecycleStateCodec.Write(writer, rows, nameOf);
    }
}
