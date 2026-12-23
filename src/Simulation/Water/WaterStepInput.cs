using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The new effective bed of a cell: terrain plus obstacle.</summary>
public readonly record struct BedElevationEdit(CellIndex Cell, Elevation Bed);

public readonly record struct WaterWithdrawal(CellIndex Cell, int System, long Requester, int Units);

public readonly record struct WaterTransfer(CellIndex Source, CellIndex Destination, int System, long Requester, int Units);

/// <summary>Water put into a cell, already summed per cell.</summary>
public readonly record struct WaterDeposit(CellIndex Cell, int Units);

/// <summary>The rain of this step on every cell of a climate region.</summary>
public readonly record struct RegionalRain(int Region, int UnitsPerCell);

/// <summary>
/// What the simulation gives a solver for one step (agua-nucleo §2). Every list is in its canonical order, with
/// no repeated key, so that the result does not depend on who asked first.
/// </summary>
public sealed class WaterStepInput
{
    private readonly IReadOnlyList<BedElevationEdit> _elevationEdits = [];
    private readonly IReadOnlyList<ChannelEdit> _channelEdits = [];
    private readonly IReadOnlyList<WaterWithdrawal> _withdrawals = [];
    private readonly IReadOnlyList<WaterTransfer> _transfers = [];
    private readonly IReadOnlyList<WaterDeposit> _deposits = [];
    private readonly IReadOnlyList<RegionalRain> _rain = [];
    private readonly IReadOnlyList<WaterDeposit> _riverInflows = [];
    private readonly IReadOnlyList<CellIndex> _outlets = [];

    /// <summary>By cell.</summary>
    public IReadOnlyList<BedElevationEdit> ElevationEdits
    {
        get => _elevationEdits;
        init => _elevationEdits = Ordered(value, edit => edit.Cell.Value, nameof(ElevationEdits));
    }

    /// <summary>By face, each face once (ADR-0020 D1).</summary>
    public IReadOnlyList<ChannelEdit> ChannelEdits
    {
        get => _channelEdits;
        init => _channelEdits = Ordered(value, edit => edit.Face.Value, nameof(ChannelEdits));
    }

    /// <summary>By cell, system and requester.</summary>
    public IReadOnlyList<WaterWithdrawal> Withdrawals
    {
        get => _withdrawals;
        init => _withdrawals = NotNegative(
            Ordered(value, take => (take.Cell.Value, take.System, take.Requester), nameof(Withdrawals)),
            take => take.Units,
            nameof(Withdrawals));
    }

    /// <summary>By source cell, system and requester.</summary>
    public IReadOnlyList<WaterTransfer> Transfers
    {
        get => _transfers;
        init => _transfers = NotNegative(
            Ordered(value, move => (move.Source.Value, move.System, move.Requester), nameof(Transfers)),
            move => move.Units,
            nameof(Transfers));
    }

    /// <summary>By cell.</summary>
    public IReadOnlyList<WaterDeposit> Deposits
    {
        get => _deposits;
        init => _deposits = NotNegative(
            Ordered(value, deposit => deposit.Cell.Value, nameof(Deposits)),
            deposit => deposit.Units,
            nameof(Deposits));
    }

    /// <summary>The river water entering the map, by cell. Apart from the deposits, to be counted as inflow.</summary>
    public IReadOnlyList<WaterDeposit> RiverInflows
    {
        get => _riverInflows;
        init => _riverInflows = NotNegative(
            Ordered(value, inflow => inflow.Cell.Value, nameof(RiverInflows)),
            inflow => inflow.Units,
            nameof(RiverInflows));
    }

    /// <summary>The cells the river leaves the map through, by cell.</summary>
    public IReadOnlyList<CellIndex> Outlets
    {
        get => _outlets;
        init => _outlets = Ordered(value, cell => cell.Value, nameof(Outlets));
    }

    /// <summary>By climate region.</summary>
    public IReadOnlyList<RegionalRain> Rain
    {
        get => _rain;
        init => _rain = NotNegative(
            Ordered(value, rain => rain.Region, nameof(Rain)),
            rain => rain.UnitsPerCell,
            nameof(Rain));
    }

    // A negative amount would make water out of nothing.
    private static ReadOnlyCollection<T> NotNegative<T>(
        ReadOnlyCollection<T> list, Func<T, int> unitsOf, string name) =>
        list.All(entry => unitsOf(entry) >= 0)
            ? list
            : throw new ArgumentException($"{name} has a negative amount.", name);

    // Copies, so that the caller cannot reorder a list once it has been checked.
    private static ReadOnlyCollection<T> Ordered<T, TKey>(IReadOnlyList<T> list, Func<T, TKey> keyOf, string name)
    {
        ArgumentNullException.ThrowIfNull(list, name);
        var copy = list.ToArray();
        var comparer = Comparer<TKey>.Default;

        for (var i = 1; i < copy.Length; i++)
        {
            if (comparer.Compare(keyOf(copy[i - 1]), keyOf(copy[i])) >= 0)
            {
                throw new ArgumentException($"{name} is not in canonical order at position {i}.", name);
            }
        }

        return Array.AsReadOnly(copy);
    }
}
