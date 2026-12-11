using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What the extraction of water reads and writes outside itself.</summary>
/// <param name="Hydrology">Serves the water.</param>
/// <param name="Homes">Where the water drunk goes back to.</param>
/// <param name="OtherSupply">Takes what is consumed that is not water.</param>
public sealed record WaterPorts(IWaterSource Hydrology, IHomeCellSource Homes, IServiceSupply OtherSupply);

/// <summary>
/// The water settlers draw and give back (necesidades, rule 13). What is drunk is withdrawn from the cell the
/// settler went to; the answer of hydrology comes later, and what was served goes back once a day to the cell
/// of the home the settler had when it drank, whether or not it is still alive.
/// </summary>
public sealed class WaterExtraction(NeedsDefinition needs, WaterPorts ports)
    : IServiceSupply, IHashableState, IDeathEvents
{
    // A universal constant: water is counted in units of 0.1 l (ADR-0004).
    private static readonly Ratio UnitsPerLitre = new(10, 1);

    // The drinks of this step, emptied when they are sent: never state between steps.
    private readonly List<(SettlerId Settler, long Units)> _drinks = [];

    // The home cell of each settler whose withdrawal is not answered yet.
    private readonly ChildTable<SettlerId, long> _pending = new();

    // The fraction of a unit that each settler has drunk and not yet withdrawn.
    private readonly ChildTable<SettlerId, Ratio> _carried = new();

    // By ascending cell, which is the order of the deposits.
    private readonly SortedDictionary<long, long> _toReturn = [];

    public string SystemId => "settlers.needs.water";

    public void Consume(in NeedConsumption consumption)
    {
        if (needs.Needs[consumption.NeedId].Source.Kind != NeedSourceKind.Water)
        {
            ports.OtherSupply.Consume(consumption);
            return;
        }

        _drinks.Add((consumption.Settler, TakeWholeUnits(consumption.Settler, consumption.Amount)));
    }

    /// <summary>
    /// Once per step, after every settler has decided: the cells they chose are fixed by then and the commands
    /// leave by settler id whatever the order the settlers decided in.
    /// </summary>
    public void SendWithdrawals(IDrinkers drinkers)
    {
        ArgumentNullException.ThrowIfNull(drinkers);
        _drinks.Sort(static (first, second) => first.Settler.Value.CompareTo(second.Settler.Value));
        foreach (var (settler, units) in _drinks)
        {
            var cell = drinkers.PlaceOf(settler)?.SourceId
                ?? throw new InvalidOperationException($"Settler {settler.Value} drinks from no cell.");
            _pending.Insert(settler, 0, ports.Homes.HomeCellOf(settler));
            ports.Hydrology.Withdraw(new WaterWithdrawal(cell, settler, units));
        }

        _drinks.Clear();
    }

    /// <returns>The litres served, scaled by k.</returns>
    public Ratio Receive(in WaterServed served, IDrinkers drinkers)
    {
        ArgumentNullException.ThrowIfNull(drinkers);
        var rows = _pending.RowsOf(served.Settler);
        if (rows.IsEmpty)
        {
            throw new InvalidOperationException($"Settler {served.Settler.Value} has no withdrawal to answer.");
        }

        if (served.Units > 0)
        {
            _toReturn[rows[0]] = _toReturn.GetValueOrDefault(rows[0]) + served.Units;
        }

        _pending.RemoveParent(served.Settler);
        drinkers.WaterAnswered(served.Settler);
        return RatioMath.Divide(new Ratio(served.Units, 1), UnitsPerLitre);
    }

    /// <summary>The daily step: gives back what has been answered since the previous one.</summary>
    public void DepositDay()
    {
        foreach (var (cell, units) in _toReturn)
        {
            ports.Hydrology.Deposit(cell, units);
        }

        _toReturn.Clear();
    }

    // The withdrawal on its way is kept: what it serves still goes back to the home.
    public void SettlerDied(SettlerId settler) => _carried.RemoveParent(settler);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _pending);
        foreach (var home in _pending.Rows)
        {
            writer.Write(home);
        }

        TableExport.WriteRows(writer, _carried);
        foreach (var fraction in _carried.Rows)
        {
            writer.Write(fraction.Numerator);
            writer.Write(fraction.Denominator);
        }

        writer.WriteCount(_toReturn.Count);
        foreach (var (cell, units) in _toReturn)
        {
            writer.Write(cell);
            writer.Write(units);
        }
    }

    internal void Import(ICanonicalReader reader)
    {
        SettlerRows.Read(reader, _pending, static from => from.ReadInt64());
        SettlerRows.Read(reader, _carried, SavedNeedsRules.ReadRatio);
        var cells = reader.ReadCount();
        for (var at = 0; at < cells; at++)
        {
            _toReturn.Add(reader.ReadInt64(), reader.ReadInt64());
        }
    }

    // The fraction that does not make a unit stays with the settler: nothing drawn is lost (ADR-0004).
    private long TakeWholeUnits(SettlerId settler, Ratio litres)
    {
        var rows = _carried.RowsOf(settler);
        var owed = RatioMath.Multiply(litres, UnitsPerLitre);
        if (!rows.IsEmpty)
        {
            owed = RatioMath.Add(owed, rows[0]);
        }

        var units = owed.Numerator / owed.Denominator;
        var rest = RatioMath.Subtract(owed, new Ratio(units, 1));
        if (rows.IsEmpty)
        {
            _carried.Insert(settler, 0, rest);
        }
        else
        {
            rows[0] = rest;
        }

        return units;
    }
}
