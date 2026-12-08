namespace TheGrass.Simulation.Commands;

/// <summary>
/// Names one chained trip among those its emitter has under way; an emitter that moves several settlers gives each
/// trip its own.
/// </summary>
public readonly record struct TripId(long Value)
{
    /// <summary>Part of no trip, which is also the default value.</summary>
    public static TripId None => default;
}

/// <summary>
/// A transfer of a chained trip (ADR-0003 D4, ADR-0002 D10). Only a type that implements this carries an instant
/// other than 0.
/// </summary>
public interface ITimedCommand
{
    /// <summary>
    /// World milliseconds from the start of the step the command applies in, below the length of a step.
    /// </summary>
    int InstantMs { get; }

    /// <summary>
    /// Once a command of a trip is rejected, those of the same emitter and trip that would apply after it in that
    /// step are discarded.
    /// </summary>
    TripId Trip { get; }
}
