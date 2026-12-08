using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>A pregnancy under way: who the father is and the counter of natural days at which it ends.</summary>
public readonly record struct Pregnancy(SettlerId Father, Ratio DueCounter);

/// <summary>
/// The pregnancies under way and the last birth of each mother (ciclo-de-vida, rules 15 and 16), keyed by the
/// mother. It does not follow deaths: whoever ends a pregnancy has to say so.
/// </summary>
public sealed class PregnancyTable : IHashableState
{
    // A mother has at most one row in each table, always under this order.
    private const int OnlyRow = 0;

    private readonly ChildTable<SettlerId, Pregnancy> _pregnancies = new();
    private readonly ChildTable<SettlerId, Ratio> _lastBirths = new();

    public string SystemId => "settlers.lifecycle.pregnancies";

    public bool IsPregnant(SettlerId mother) => TryGet(mother, out _);

    public bool TryGet(SettlerId mother, out Pregnancy pregnancy) => TryRead(_pregnancies, mother, out pregnancy);

    /// <summary>Throws <see cref="InvalidOperationException"/> if she is already pregnant.</summary>
    public void Start(SettlerId mother, Pregnancy pregnancy) => _pregnancies.Insert(mother, OnlyRow, pregnancy);

    /// <summary>The women with a pregnancy under way, by id. Only valid until a pregnancy starts or ends.</summary>
    public ReadOnlySpan<SettlerId> Mothers => throw new NotImplementedException();

    /// <summary>Ends the pregnancy of the mother, if any, with no birth: there is no postpartum time.</summary>
    public void Lose(SettlerId mother) => throw new NotImplementedException();

    /// <summary>The counter at which her last birth was sent; false if she never gave birth.</summary>
    public bool TryGetLastBirth(SettlerId mother, out Ratio counter) => TryRead(_lastBirths, mother, out counter);

    /// <summary>Ends the pregnancy of the mother, if any, with a birth at <paramref name="counter"/>.</summary>
    public void RecordBirth(SettlerId mother, Ratio counter)
    {
        _pregnancies.RemoveParent(mother);
        _lastBirths.RemoveParent(mother);
        _lastBirths.Insert(mother, OnlyRow, counter);
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _pregnancies);
        writer.WriteBlock<Pregnancy>(_pregnancies.Rows);
        TableExport.WriteRows(writer, _lastBirths);
        writer.WriteBlock<Ratio>(_lastBirths.Rows);
    }

    private static bool TryRead<T>(ChildTable<SettlerId, T> table, SettlerId mother, out T value)
        where T : struct
    {
        var rows = table.RowsOf(mother);
        value = rows.IsEmpty ? default : rows[0];
        return !rows.IsEmpty;
    }
}
