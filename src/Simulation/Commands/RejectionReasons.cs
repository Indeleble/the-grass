namespace TheGrass.Simulation.Commands;

/// <summary>
/// The rejection reasons that every owner gives alike. Their ids are negative so that they never clash with those
/// an owner declares, which are positive.
/// </summary>
public static class RejectionReasons
{
    /// <summary>
    /// The evaluation at the time of applying is not the one the player confirmed (ADR-0003 D7).
    /// </summary>
    public static ReasonCode ResultChanged => new(-1);

    /// <summary>
    /// An earlier transfer of the same chained trip was rejected, so this one was not even validated (ADR-0003 D6).
    /// </summary>
    public static ReasonCode TripDiscarded => new(-2);
}
