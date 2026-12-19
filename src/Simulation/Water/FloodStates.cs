using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary><c>flood_margin_m</c> and <c>flood_hysteresis_m</c> (hydrology rule 14).</summary>
public readonly record struct FloodLimits(double MarginM, double HysteresisM);

/// <summary>
/// Which cells are Flooded on the day (hydrology rule 14) and the lists of those that entered and left the state,
/// by cell index, for the alerts (ADR-0022 D5). A cell is Flooded when its visible water is connected to the river
/// channel through faces with visible water and its surface is more than the margin above the bank beside it; it
/// stops being so when it loses that connection or its surface falls below the bank plus the margin less the
/// hysteresis. A cell of the channel never is.
/// </summary>
/// <remarks>
/// The hysteresis needs no state of its own: it reads whether the cell was Flooded on the day before, which
/// <see cref="CellWaterStates"/> keeps and saves. The lists are of the last day evaluated and are not saved: the
/// alerts read them in the same step.
/// </remarks>
public sealed class FloodStates
{
    // Universal: water units in a metre of depth over a cell.
    private const long WaterUnitsPerMetre = CpuWaterSolver.UnitsPerElevationUnit * Elevation.UnitsPerMetre;

    private readonly BankElevation _banks;
    private readonly CellIndex[] _channel;
    private readonly bool[] _isChannel;
    private readonly Func<CellIndex, Elevation> _bed;
    private readonly long _enterUnits;
    private readonly long _stayUnits;
    private readonly bool[] _connected;
    private readonly bool[] _flooded;
    private readonly Stack<int> _reached = new();
    private readonly List<CellIndex> _entered = [];
    private readonly List<CellIndex> _left = [];

    /// <param name="banks">The bank beside each cell.</param>
    /// <param name="channel">The cells of the river channel in the static map of the water, in any order.</param>
    /// <param name="bed">The bed the water stands on, which the terrain may change during the game.</param>
    /// <param name="limits">From data/.</param>
    public FloodStates(
        BankElevation banks, IReadOnlyList<CellIndex> channel, Func<CellIndex, Elevation> bed, FloodLimits limits)
    {
        ArgumentNullException.ThrowIfNull(banks);
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(bed);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.HysteresisM, nameof(limits));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limits.HysteresisM, limits.MarginM, nameof(limits));

        var cells = banks.Shape.CellCount;
        _banks = banks;
        _channel = [.. channel];
        _isChannel = new bool[cells];
        foreach (var cell in _channel)
        {
            _isChannel[cell.Value] = true;
        }

        _bed = bed;
        _enterUnits = WaterUnits(limits.MarginM);
        _stayUnits = _enterUnits - WaterUnits(limits.HysteresisM);
        _connected = new bool[cells];
        _flooded = new bool[cells];
    }

    /// <summary>The cells that became Flooded on the last day evaluated, ascending.</summary>
    public IReadOnlyList<CellIndex> Entered => _entered;

    /// <summary>The cells that stopped being Flooded on the last day evaluated, ascending.</summary>
    public IReadOnlyList<CellIndex> Left => _left;

    internal bool IsFlooded(int cell) => _flooded[cell];

    /// <param name="water">The photo of the day, by cell.</param>
    /// <param name="visibleUnits">The least water of a cell whose sheet is seen.</param>
    /// <param name="before">The states of the day before.</param>
    internal void Evaluate(ReadOnlySpan<int> water, int visibleUnits, ReadOnlySpan<CellWaterState> before)
    {
        if (water.Length != _flooded.Length || before.Length != _flooded.Length)
        {
            throw new ArgumentException(
                $"A photo of {water.Length} cells cannot be evaluated on a map of {_flooded.Length}.", nameof(water));
        }

        ConnectToTheChannel(water, visibleUnits);
        _entered.Clear();
        _left.Clear();
        for (var index = 0; index < _flooded.Length; index++)
        {
            var was = before[index] == CellWaterState.Flooded;
            var now = _connected[index] && !_isChannel[index] && IsAboveTheBank(new CellIndex(index), water[index], was);
            _flooded[index] = now;
            if (now != was)
            {
                (now ? _entered : _left).Add(new CellIndex(index));
            }
        }
    }

    // The cells with visible water reached from the channel through faces with visible water on both sides, the
    // only way water goes from cell to cell.
    private void ConnectToTheChannel(ReadOnlySpan<int> water, int visibleUnits)
    {
        Array.Clear(_connected);
        foreach (var cell in _channel)
        {
            Reach(cell.Value, water, visibleUnits);
        }

        var shape = _banks.Shape;
        while (_reached.TryPop(out var index))
        {
            var (x, z) = (index % shape.WidthCells, index / shape.WidthCells);
            if (x > 0)
            {
                Reach(index - 1, water, visibleUnits);
            }

            if (x < shape.WidthCells - 1)
            {
                Reach(index + 1, water, visibleUnits);
            }

            if (z > 0)
            {
                Reach(index - shape.WidthCells, water, visibleUnits);
            }

            if (z < shape.HeightCells - 1)
            {
                Reach(index + shape.WidthCells, water, visibleUnits);
            }
        }
    }

    private void Reach(int index, ReadOnlySpan<int> water, int visibleUnits)
    {
        if (!_connected[index] && water[index] >= visibleUnits)
        {
            _connected[index] = true;
            _reached.Push(index);
        }
    }

    // «Supera en más de» to enter and «baja de» to leave: both strict.
    private bool IsAboveTheBank(CellIndex cell, int water, bool wasFlooded)
    {
        if (!_banks.TryGetAt(cell, out var bank))
        {
            return false;
        }

        var surface = (_bed(cell).Units * CpuWaterSolver.UnitsPerElevationUnit) + water;
        var bankUnits = bank.Units * CpuWaterSolver.UnitsPerElevationUnit;

        return wasFlooded ? surface >= bankUnits + _stayUnits : surface > bankUnits + _enterUnits;
    }

    private static long WaterUnits(double metres) => (long)Math.Round(metres * WaterUnitsPerMetre);
}
