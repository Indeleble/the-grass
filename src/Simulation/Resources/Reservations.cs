using System;

namespace TheGrass.Simulation.Resources;

/// <summary>What a consumer takes when there is less than it asks for (rule 8): its own decision.</summary>
public enum ReservationMode
{
    AllOrNothing = 1,
    Partial = 2,
}

/// <summary>
/// What a reservation takes from each part of a lot. A group takes its own commitment first and only then what is
/// free, so that what it committed never passes through free where another consumer could take it (rule 8).
/// </summary>
internal readonly record struct ReservationGrant(long FromCommitted, long FromFree)
{
    public long Total => FromCommitted + FromFree;

    public static ReservationGrant Of(long wanted, long committed, long free, ReservationMode mode)
    {
        var fromCommitted = Math.Min(wanted, committed);
        var grant = new ReservationGrant(fromCommitted, Math.Min(wanted - fromCommitted, free));
        return mode == ReservationMode.AllOrNothing && grant.Total < wanted ? default : grant;
    }
}
