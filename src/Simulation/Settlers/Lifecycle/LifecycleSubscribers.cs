using System;
using System.Collections.Generic;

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
    public LifecycleSubscribers(IEnumerable<DeathSubscriber> deaths, IEnumerable<BirthSubscriber> births)
    {
    }

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father) => throw new NotImplementedException();
}
