using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// An external subscriber of phase 4 (ADR-0002 D2): it reads the day close and only changes the world by sending
/// commands, which apply in phase 1 of the next step.
/// </summary>
public interface IStepSubscriber
{
    /// <summary>Text id of its emitter, which also orders it among the subscribers.</summary>
    string Id { get; }

    /// <summary><see cref="CommandOrigin.Mod"/> for a mod, <see cref="CommandOrigin.System"/> for the rest.</summary>
    CommandOrigin Origin { get; }

    /// <summary>
    /// Called once per announcement of a day close; <paramref name="commands"/> is bound to this subscriber.
    /// </summary>
    void OnAnnouncement(CalendarChange change, in StepContext context, ICommandSink commands);
}

/// <summary>Where the failure of a mod is noted. It is diagnostic: it is neither saved nor hashed.</summary>
public interface ISubscriberErrorSink
{
    void Report(string subscriberId, Exception failure);
}
