using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// Delivers the day close to the external subscribers, in phase 4 (ADR-0002 D2): announcement by announcement
/// and, within each, in the ordinal order of their ids.
/// </summary>
public sealed class SubscriberPhase : IStepProcess
{
    private readonly CommandQueue _commands;
    private readonly CommandTypeRegistry _types;
    private readonly ISubscriberErrorSink _errors;
    private readonly Registration[] _subscribers;

    /// <summary>
    /// <paramref name="types"/> is the registry of <paramref name="commands"/>. Throws
    /// <see cref="ArgumentException"/> on a subscriber that is neither a mod nor a system,
    /// <see cref="KeyNotFoundException"/> on an id that is not an emitter and
    /// <see cref="InvalidOperationException"/> on a subscriber listed twice.
    /// </summary>
    public SubscriberPhase(
        CommandQueue commands,
        CommandTypeRegistry types,
        IEnumerable<IStepSubscriber> subscribers,
        ISubscriberErrorSink errors)
    {
        _commands = commands;
        _types = types;
        _errors = errors;
        _subscribers = InOrder(commands, subscribers);
    }

    public ProcessDescriptor Descriptor { get; } =
        new("loop.subscribers", StepPhase.Subscribers, Cadence.EveryStep, [], []);

    public void Run(in StepContext context)
    {
        if (context.Announcement is not { } announcement)
        {
            return;
        }

        foreach (var change in announcement.Changes)
        {
            foreach (var registration in _subscribers)
            {
                Deliver(in registration, change, in context);
            }
        }
    }

    private static Registration[] InOrder(CommandQueue commands, IEnumerable<IStepSubscriber> subscribers)
    {
        var ordered = subscribers
            .OrderBy(subscriber => subscriber.Id, StringComparer.Ordinal)
            .ThenBy(subscriber => subscriber.Origin)
            .Select(subscriber => new Registration(subscriber, SinkOf(commands, subscriber)))
            .ToArray();

        // Two on one emitter would run in the order of loading.
        for (var index = 1; index < ordered.Length; index++)
        {
            if (ReferenceEquals(ordered[index - 1].Commands, ordered[index].Commands))
            {
                throw new InvalidOperationException(
                    $"Subscriber '{ordered[index].Subscriber.Id}' is listed twice.");
            }
        }

        return ordered;
    }

    private static ICommandSink SinkOf(CommandQueue commands, IStepSubscriber subscriber) => subscriber.Origin switch
    {
        CommandOrigin.System => commands.SinkForSystem(subscriber.Id),
        CommandOrigin.Mod => commands.SinkForMod(subscriber.Id),
        _ => throw new ArgumentException(
            $"Subscriber '{subscriber.Id}' declares origin {subscriber.Origin}, which cannot subscribe.",
            nameof(subscriber)),
    };

    private void Deliver(in Registration registration, CalendarChange change, in StepContext context)
    {
        // A system that throws is a defect of the game, as a process is; only a mod is contained.
        if (registration.Subscriber.Origin == CommandOrigin.Mod)
        {
            DeliverToMod(in registration, change, in context);
        }
        else
        {
            registration.Subscriber.OnAnnouncement(change, in context, registration.Commands);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Whatever a mod throws must not stop the game (ADR-0003 D10).")]
    private void DeliverToMod(in Registration registration, CalendarChange change, in StepContext context)
    {
        var mod = registration.Subscriber;

        // Disposing of a call that is not committed drops what it sent.
        using var call = ModCommandScope.Open(_commands, _types, mod.Id);
        try
        {
            mod.OnAnnouncement(change, in context, registration.Commands);
        }
        catch (Exception failure)
        {
            _errors.Report(mod.Id, failure);
            return;
        }

        call.Commit();
    }

    private readonly record struct Registration(IStepSubscriber Subscriber, ICommandSink Commands);
}
