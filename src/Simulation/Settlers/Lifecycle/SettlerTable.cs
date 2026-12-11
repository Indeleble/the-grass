using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The sheets of all settlers, living and dead. A Deceased sheet is never removed or compacted, so the
/// table only grows and an id is never reused (ciclo-de-vida, rules 1 and 2; ADR-0006, D1).
/// </summary>
public sealed class SettlerTable : IHashableState
{
    private const string OwnerId = "settlers.lifecycle";

    private readonly EntityTable<SettlerId> _table = new();
    private readonly Column<Sex> _sex;
    private readonly Column<Orientation> _orientation;
    private readonly Column<NameRef> _name;
    private readonly Column<Ratio> _birthCounter;
    private readonly OwnerIndex<SettlerId, SettlerId> _mothers;
    private readonly OwnerIndex<SettlerId, SettlerId> _fathers;
    private readonly Column<SettlerId> _partner;
    private readonly Column<LifecycleState> _state;
    private readonly Column<Ratio> _deathCounter;
    private readonly Column<Ratio> _deathAge;
    private readonly Column<int> _deathCause;

    // Derived from _state, so neither hashed nor saved (ADR-0015, D2). It follows each change at once, with
    // no refresh point: ids are issued in order and a settler dies once.
    private readonly List<SettlerId> _living = [];

    public SettlerTable()
    {
        _sex = _table.AddColumn<Sex>(OwnerId);
        _orientation = _table.AddColumn<Orientation>(OwnerId);
        _name = _table.AddColumn<NameRef>(OwnerId);
        _birthCounter = _table.AddColumn<Ratio>(OwnerId);
        _mothers = _table.AddOwnerIndex<SettlerId>(OwnerId);
        _fathers = _table.AddOwnerIndex<SettlerId>(OwnerId);
        _partner = _table.AddColumn<SettlerId>(OwnerId);
        _state = _table.AddColumn<LifecycleState>(OwnerId);
        _deathCounter = _table.AddColumn<Ratio>(OwnerId);
        _deathAge = _table.AddColumn<Ratio>(OwnerId);
        _deathCause = _table.AddColumn<int>(OwnerId);
        _table.CloseColumnRegistry();
    }

    public string SystemId => OwnerId;

    public int Count => _table.Count;

    public int AliveCount => _living.Count;

    /// <summary>Goes up with every change of a sheet, for whoever caches them; neither hashed nor saved.</summary>
    public long Revision { get; private set; }

    /// <summary>The living settlers in id order; valid until the next <see cref="Add"/> or death.</summary>
    public ReadOnlySpan<SettlerId> LivingIds => CollectionsMarshal.AsSpan(_living);

    public SettlerId Add(NewSettler settler)
    {
        var id = _table.Add();
        var row = _table.Count - 1;
        _sex[row] = settler.Sex;
        _orientation[row] = settler.Orientation;
        _name[row] = settler.Name;
        _birthCounter[row] = settler.BirthCounter;
        _mothers.SetOwner(row, settler.Mother);
        _fathers.SetOwner(row, settler.Father);
        _living.Add(id);
        Revision++;
        return id;
    }

    public bool TryGet(SettlerId id, out SettlerRecord record)
    {
        if (!_table.TryGetRow(id, out var row))
        {
            record = default;
            return false;
        }

        record = new SettlerRecord(
            id,
            _sex[row],
            _orientation[row],
            _name[row],
            _birthCounter[row],
            _mothers.Owners[row],
            _fathers.Owners[row],
            _partner[row],
            _state[row],
            new Death(_deathCounter[row], _deathAge[row], _deathCause[row]));
        return true;
    }

    public SettlerRecord Get(SettlerId id) =>
        TryGet(id, out var record) ? record : throw UnknownSettler(id);

    public bool IsAlive(SettlerId id) => _table.TryGetRow(id, out var row) && _state[row] == LifecycleState.Alive;

    public void SetPartner(SettlerId id, SettlerId partner)
    {
        _partner[RowOf(id)] = partner;
        Revision++;
    }

    /// <summary>Freezes the sheet: nothing else of it changes afterwards, the partner included.</summary>
    public void MarkDeceased(SettlerId id, Death death)
    {
        var row = RowOf(id);
        if (_state[row] == LifecycleState.Deceased)
        {
            throw new InvalidOperationException($"Settler {id.Value} is already deceased.");
        }

        _state[row] = LifecycleState.Deceased;
        _deathCounter[row] = death.Counter;
        _deathAge[row] = death.AgeYears;
        _deathCause[row] = death.CauseCode;
        _living.RemoveAt(_living.BinarySearch(id));
        Revision++;
    }

    /// <summary>Builds the living index from the sheets, as a load has to.</summary>
    internal void RebuildLivingIds()
    {
        _living.Clear();
        for (var row = 0; row < _table.Count; row++)
        {
            if (_state[row] == LifecycleState.Alive)
            {
                _living.Add(_table.IdAt(row));
            }
        }
    }

    /// <summary>Children are not stored: they are the sheets that name this settler as a parent.</summary>
    public IReadOnlyList<SettlerId> ChildrenOf(SettlerId parent)
    {
        var children = new List<SettlerId>();
        children.AddRange(_mothers.OwnedBy(parent));
        children.AddRange(_fathers.OwnedBy(parent));
        children.Sort(static (left, right) => left.Value.CompareTo(right.Value));
        return children;
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteOwnedRows(writer, _table);
        writer.WriteBlock<Sex>(_sex.Rows);
        writer.WriteBlock<Orientation>(_orientation.Rows);
        writer.WriteBlock<NameRef>(_name.Rows);
        writer.WriteBlock<Ratio>(_birthCounter.Rows);
        writer.WriteBlock(_mothers.Owners.Rows);
        writer.WriteBlock(_fathers.Owners.Rows);
        writer.WriteBlock<SettlerId>(_partner.Rows);
        writer.WriteBlock<LifecycleState>(_state.Rows);
        writer.WriteBlock<Ratio>(_deathCounter.Rows);
        writer.WriteBlock<Ratio>(_deathAge.Rows);
        writer.WriteBlock<int>(_deathCause.Rows);
    }

    private int RowOf(SettlerId id) =>
        _table.TryGetRow(id, out var row) ? row : throw UnknownSettler(id);

    private static ArgumentException UnknownSettler(SettlerId id) =>
        new($"There is no settler {id.Value}.", nameof(id));
}
