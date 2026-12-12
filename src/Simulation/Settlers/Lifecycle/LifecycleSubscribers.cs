using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>A system that reacts to deaths, under its stable system id.</summary>
public sealed record DeathSubscriber(string SystemId, IDeathEvents Listener);

/// <summary>A system that reacts to births, under its stable system id.</summary>
public sealed record BirthSubscriber(string SystemId, IBirthSubscribers Listener);

/// <summary>
/// Hands each death and birth to every subscriber, in ordinal order of their system ids (ADR-0029 D4), so that the
/// result never depends on the order they were registered in.
/// </summary>
public sealed class LifecycleSubscribers : IDeathEvents, IBirthSubscribers
{
    private readonly IDeathEvents[] _deaths;
    private readonly IBirthSubscribers[] _births;

    public LifecycleSubscribers(IEnumerable<DeathSubscriber> deaths, IEnumerable<BirthSubscriber> births)
    {
        _deaths = InSystemOrder(deaths, subscriber => subscriber.SystemId, "deaths")
            .Select(subscriber => subscriber.Listener)
            .ToArray();
        _births = InSystemOrder(births, subscriber => subscriber.SystemId, "births")
            .Select(subscriber => subscriber.Listener)
            .ToArray();
    }

    public void SettlerDied(SettlerId settler)
    {
        foreach (var listener in _deaths)
        {
            listener.SettlerDied(settler);
        }
    }

    public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father)
    {
        foreach (var listener in _births)
        {
            listener.ChildBorn(child, mother, father);
        }
    }

    private static T[] InSystemOrder<T>(IEnumerable<T> subscribers, Func<T, string> systemId, string events)
    {
        var ordered = subscribers.OrderBy(systemId, StringComparer.Ordinal).ToArray();
        for (var i = 1; i < ordered.Length; i++)
        {
            if (string.Equals(systemId(ordered[i - 1]), systemId(ordered[i]), StringComparison.Ordinal))
            {
                throw new ArgumentException($"System '{systemId(ordered[i])}' subscribes to {events} twice.");
            }
        }

        return ordered;
    }
}
