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
/// What the soil water of the map runs on (ADR-0013 D9). It goes in with the first soil work after a load, which
/// takes the layers of the whole map, and again when they change, which only takes the dirty chunks.
/// </summary>
/// <param name="Layers">The layers of every cell. A solver keeps its own copy.</param>
/// <param name="Closed">The faces no lateral moisture goes through.</param>
/// <param name="DryMoistureQ16">"humedad_seco_max_pct" as a fraction in Q16; the one of the first ground stays.</param>
public sealed record SoilGround(SoilLayers Layers, ClosedFaces Closed, int DryMoistureQ16)
{
    /// <summary>The reaches of the aquifer, which the percolation factors of a step are for.</summary>
    public AquiferReaches? Reaches { get; init; }

    /// <summary>The chunks whose layers have changed since the last ground, as <see cref="SoilLayers.Refresh"/> gives them.</summary>
    public IReadOnlyList<TerrainChunk> DirtyChunks { get; init; } = [];
}

/// <summary>The soil moisture substep that runs with a step (ADR-0013 D2).</summary>
/// <param name="NaturalDaysQ16">The time it integrates, as <see cref="SoilSubstepPlanner"/> gives it.</param>
/// <param name="Et0PerDay">Reference evapotranspiration of the date of the step, in units f a natural day.</param>
public readonly record struct SoilSubstepInput(int NaturalDaysQ16, long Et0PerDay);

/// <summary>
/// What the simulation gives a solver for one step (agua-nucleo §2). Every list is in its canonical order, with
/// no repeated key, so that the result does not depend on who asked first.
/// </summary>
public sealed record WaterStepInput
{
    // One whole in Q16.
    private const int WholeQ16 = 1 << 16;

    private readonly IReadOnlyList<BedElevationEdit> _elevationEdits = [];
    private readonly IReadOnlyList<ChannelEdit> _channelEdits = [];
    private readonly IReadOnlyList<WaterWithdrawal> _withdrawals = [];
    private readonly IReadOnlyList<WaterTransfer> _transfers = [];
    private readonly IReadOnlyList<WaterDeposit> _deposits = [];
    private readonly IReadOnlyList<RegionalRain> _rain = [];
    private readonly IReadOnlyList<WaterDeposit> _riverInflows = [];
    private readonly IReadOnlyList<CellIndex> _outlets = [];
    private readonly IReadOnlyList<WaterDeposit> _soilAdditions = [];
    private readonly IReadOnlyList<int> _percolationFactorsQ16 = [];
    private readonly SoilSubstepInput? _soilSubstep;
    private readonly StormStep? _storm;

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

    /// <summary>The ground of the soil, or null in a step that brings none.</summary>
    public SoilGround? SoilGround { get; init; }

    /// <summary>Null in a step without a soil substep.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A negative time or demand.</exception>
    public SoilSubstepInput? SoilSubstep
    {
        get => _soilSubstep;
        init
        {
            if (value is { } substep)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(substep.NaturalDaysQ16, nameof(SoilSubstep));
                ArgumentOutOfRangeException.ThrowIfNegative(substep.Et0PerDay, nameof(SoilSubstep));
            }

            _soilSubstep = value;
        }
    }

    /// <summary>Water put into the soil, by cell: it fills the gap of the layer and the rest goes to the sheet.</summary>
    public IReadOnlyList<WaterDeposit> SoilAdditions
    {
        get => _soilAdditions;
        init => _soilAdditions = NotNegative(
            Ordered(value, addition => addition.Cell.Value, nameof(SoilAdditions)),
            addition => addition.Units,
            nameof(SoilAdditions));
    }

    /// <summary>The storm of a game with soil water, in each of its steps; it stands in for <see cref="Rain"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A negative depth, or two fractions that are not one after the other within the whole.
    /// </exception>
    public StormStep? Storm
    {
        get => _storm;
        init
        {
            if (value is { } storm)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(storm.TotalDepth, nameof(Storm));
                ArgumentOutOfRangeException.ThrowIfNegative(storm.CumulativeBeforeQ16, nameof(Storm));
                ArgumentOutOfRangeException.ThrowIfLessThan(
                    storm.CumulativeAfterQ16, storm.CumulativeBeforeQ16, nameof(Storm));
                ArgumentOutOfRangeException.ThrowIfGreaterThan(storm.CumulativeAfterQ16, WholeQ16, nameof(Storm));
            }

            _storm = value;
        }
    }

    /// <summary>
    /// How much of the percolation of each reach of the aquifer goes through in this step, in Q16 (ADR-0013 D6);
    /// empty is all of it.
    /// </summary>
    /// <exception cref="ArgumentException">A factor under none or over the whole.</exception>
    public IReadOnlyList<int> PercolationFactorsQ16
    {
        get => _percolationFactorsQ16;
        init
        {
            ArgumentNullException.ThrowIfNull(value, nameof(PercolationFactorsQ16));
            _percolationFactorsQ16 = value.All(factor => factor is >= 0 and <= WholeQ16)
                ? Array.AsReadOnly(value.ToArray())
                : throw new ArgumentException("A percolation factor is not a fraction.", nameof(PercolationFactorsQ16));
        }
    }

    /// <summary>The same step with a river that brings no water (D104).</summary>
    public WaterStepInput WithoutRiver() => this with { RiverInflows = [] };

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
