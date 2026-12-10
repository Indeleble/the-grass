using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What a settler would reserve, before knowing what the settlers ahead of it take.</summary>
/// <param name="Level">Its level of the need.</param>
/// <param name="Wanted">With the amount it wants.</param>
/// <param name="Free">The free stock of the source, as published for the step.</param>
public readonly record struct ReservationWish(Ratio Level, StockReservation Wanted, Ratio Free);

/// <summary>The requests of one step, sent in order of need (necesidades, rule 29). Not state.</summary>
public sealed class ReservationPlanner
{
    public void Add(in ReservationWish wish) => throw new NotImplementedException();

    /// <summary>Sends the requests, lowest level first and then lowest settler, and forgets them.</summary>
    public void SendTo(INeedReservations stock) => throw new NotImplementedException();
}
