using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>Phase 7 of a step: calls every state publisher in ordinal order of its id.</summary>
public sealed class PublisherRegistry : IStepPublisher
{
    private readonly List<IStatePublisher> _publishers = [];
    private readonly PublicationPool _pool = new();
    private readonly PublicationWriter _writer;

    public PublisherRegistry()
    {
        _writer = new PublicationWriter(_pool);
    }

    /// <summary>Where the main thread takes the publications from.</summary>
    public ISimulationView View => _pool;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> if a publisher with the same id is already registered.
    /// </summary>
    public void Register(IStatePublisher publisher)
    {
        var position = 0;
        while (position < _publishers.Count)
        {
            var order = string.CompareOrdinal(_publishers[position].PublisherId, publisher.PublisherId);
            if (order == 0)
            {
                throw new InvalidOperationException(
                    $"A state publisher with id '{publisher.PublisherId}' is already registered.");
            }

            if (order > 0)
            {
                break;
            }

            position++;
        }

        _publishers.Insert(position, publisher);
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> if the layer already has an owner.</summary>
    public void Register(IDailyLayerSource source) => throw new NotImplementedException();

    /// <summary>
    /// Publishes the last step again, between two steps, if the view has changed its interest since: a paused game
    /// runs no phase 7. It carries the state only, and no events or chunks, which that step already delivered. Returns
    /// false if there was nothing to publish. It belongs to the simulation thread.
    /// </summary>
    public bool PublishBetweenSteps() => throw new NotImplementedException();

    public void Publish(in StepContext context)
    {
        var publish = new PublishContext(context);
        _pool.Open(context.Step);
        foreach (var publisher in _publishers)
        {
            publisher.Publish(in publish, _writer);
        }

        _pool.Submit();
    }
}
