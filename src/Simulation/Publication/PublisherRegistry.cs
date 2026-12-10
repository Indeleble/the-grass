using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>Phase 7 of a step: calls every state publisher in ordinal order of its id.</summary>
public sealed class PublisherRegistry : IStepPublisher
{
    private readonly List<IStatePublisher> _publishers = [];
    private readonly PublicationWriter _writer;

    public PublisherRegistry()
    {
        _writer = new PublicationWriter(Latest);
    }

    /// <summary>
    /// The sealed publication of the last step. There is a single buffer, which the next step writes again.
    /// </summary>
    public StepPublication Latest { get; } = new();

    /// <summary>Where the main thread takes the publications from.</summary>
    public ISimulationView View => throw new NotImplementedException();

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

    public void Publish(in StepContext context)
    {
        var publish = new PublishContext(context);
        Latest.Open(context.Step);
        foreach (var publisher in _publishers)
        {
            publisher.Publish(in publish, _writer);
        }

        Latest.Seal();
    }
}
