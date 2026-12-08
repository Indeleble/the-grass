using System.Reflection;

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

internal delegate (int InstantMs, TripId Trip) TimingReader<TCommand>(in TCommand command)
    where TCommand : struct;

internal static class CommandTiming<TCommand>
    where TCommand : struct
{
    /// <summary>Reads the instant and trip of a command of this type; null for a type that is not timed.</summary>
    public static readonly TimingReader<TCommand>? Read =
        typeof(ITimedCommand).IsAssignableFrom(typeof(TCommand)) ? CommandTiming.ReaderOf<TCommand>() : null;
}

internal static class CommandTiming
{
    // Bound by reflection, once per type: whoever handles commands cannot demand ITimedCommand of its type
    // parameter, and casting to the interface would box the command at every emission.
    public static TimingReader<TCommand> ReaderOf<TCommand>()
        where TCommand : struct =>
        typeof(CommandTiming)
            .GetMethod(nameof(ReadTimed), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(typeof(TCommand))
            .CreateDelegate<TimingReader<TCommand>>();

    private static (int InstantMs, TripId Trip) ReadTimed<TCommand>(in TCommand command)
        where TCommand : struct, ITimedCommand => (command.InstantMs, command.Trip);
}
