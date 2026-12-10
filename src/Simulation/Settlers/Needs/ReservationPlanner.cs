using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What a settler would reserve, before knowing what the settlers ahead of it take.</summary>
/// <param name="Level">Its level of the need.</param>
/// <param name="Wanted">With the amount it wants.</param>
/// <param name="Free">The free stock of the source, as published for the step.</param>
public readonly record struct ReservationWish(Ratio Level, StockReservation Wanted, Ratio Free);

/// <summary>
/// The requests of one step, sent in order of need (necesidades, rule 29). Not state: it is empty between steps.
/// </summary>
public sealed class ReservationPlanner
{
    private static readonly Comparison<ReservationWish> ByUrgency = static (first, second) =>
    {
        var byLevel = first.Level.CompareTo(second.Level);
        return byLevel != 0 ? byLevel : first.Wanted.Settler.Value.CompareTo(second.Wanted.Settler.Value);
    };

    private readonly List<ReservationWish> _wishes = [];

    // What this step has already asked of each source. Only looked up, never iterated.
    private readonly Dictionary<(int NeedId, long SourceId), Ratio> _taken = [];

    public void Add(in ReservationWish wish) => _wishes.Add(wish);

    /// <summary>
    /// Sends the requests, lowest level first and then lowest settler, each for what the ones ahead of it have
    /// left, and forgets them. The order of the requests is the order of the commands (ADR-0015 D3).
    /// </summary>
    public void SendTo(INeedReservations stock)
    {
        ArgumentNullException.ThrowIfNull(stock);
        _wishes.Sort(ByUrgency);
        foreach (var wish in _wishes)
        {
            var key = (wish.Wanted.NeedId, wish.Wanted.SourceId);
            var taken = _taken.GetValueOrDefault(key);
            var left = RatioMath.Subtract(wish.Free, taken);
            var amount = wish.Wanted.Amount > left ? left : wish.Wanted.Amount;
            if (amount.Numerator > 0)
            {
                _taken[key] = RatioMath.Add(taken, amount);
                stock.Reserve(wish.Wanted with { Amount = amount });
            }
        }

        _wishes.Clear();
        _taken.Clear();
    }
}
