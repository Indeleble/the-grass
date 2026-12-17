using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>What a reach still has to pour, in units f, and the steps left to do it. Part of the state.</summary>
public readonly record struct ReachDischargeState(long OwedFine, int StepsLeft);

/// <summary>
/// Pours the discharge of a day into the channel and pond cells of each reach along the steps of the next
/// one, the same to every cell, in whole units of 0.1 L (hydrology rule 10, ADR-0013 D6). What does not make
/// a whole share is owed by the reach to the next day.
/// </summary>
public sealed class ReachDischarge
{
    // Units f in a unit of 0.1 L (ADR-0013 D3).
    private const long FinePerTenthOfLitre = 65_536;

    private readonly AquiferReaches _reaches;
    private readonly int _stepsPerDay;
    private readonly ReachDischargeState[] _states;

    public ReachDischarge(AquiferReaches reaches, int stepsPerDay)
    {
        ArgumentNullException.ThrowIfNull(reaches);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerDay);

        _reaches = reaches;
        _stepsPerDay = stepsPerDay;
        _states = new ReachDischargeState[reaches.Count];
    }

    /// <param name="discharge">The discharge of each reach at the close of the day, in units f.</param>
    public void BeginDay(IReadOnlyList<long> discharge)
    {
        ArgumentNullException.ThrowIfNull(discharge);
        ArgumentOutOfRangeException.ThrowIfNotEqual(discharge.Count, _states.Length, nameof(discharge));
        for (var reach = 0; reach < _states.Length; reach++)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(discharge[reach], nameof(discharge));
            if (discharge[reach] > 0 && _reaches.ChannelCellsOf(reach).Count == 0)
            {
                throw new ArgumentException($"Reach {reach} has no channel cell to discharge into.", nameof(discharge));
            }
        }

        for (var reach = 0; reach < _states.Length; reach++)
        {
            _states[reach] = new ReachDischargeState(checked(_states[reach].OwedFine + discharge[reach]), _stepsPerDay);
        }
    }

    /// <summary>The deposits of the next step, by reach and then by cell.</summary>
    public IReadOnlyList<WaterDeposit> TakeStep()
    {
        var deposits = new List<WaterDeposit>();
        for (var reach = 0; reach < _states.Length; reach++)
        {
            if (_states[reach].StepsLeft > 0)
            {
                _states[reach] = Pour(_states[reach], _reaches.ChannelCellsOf(reach), deposits);
            }
        }

        return deposits;
    }

    public ReachDischargeState StateOf(int reach) => _states[reach];

    public void Restore(ReadOnlySpan<ReachDischargeState> states)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(states.Length, _states.Length, nameof(states));
        foreach (var state in states)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(state.OwedFine, nameof(states));
            ArgumentOutOfRangeException.ThrowIfNegative(state.StepsLeft, nameof(states));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(state.StepsLeft, _stepsPerDay, nameof(states));
        }

        states.CopyTo(_states);
    }

    // Dividing what is owed by the steps left spreads it evenly without keeping the total of the day.
    private static ReachDischargeState Pour(
        ReachDischargeState state, IReadOnlyList<CellIndex> cells, List<WaterDeposit> deposits)
    {
        var share = cells.Count == 0 ? 0 : state.OwedFine / ((long)state.StepsLeft * cells.Count * FinePerTenthOfLitre);
        if (share > 0)
        {
            var units = checked((int)share);
            foreach (var cell in cells)
            {
                deposits.Add(new WaterDeposit(cell, units));
            }
        }

        return new ReachDischargeState(state.OwedFine - (share * cells.Count * FinePerTenthOfLitre), state.StepsLeft - 1);
    }
}
