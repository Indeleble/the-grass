using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>Phase 7 of a step: calls every state publisher in ordinal order of its id.</summary>
public sealed class PublisherRegistry : IStepPublisher
{
    private readonly List<IStatePublisher> _publishers = [];
    private readonly PublicationPool _pool;
    private readonly PublicationWriter _writer;
    private readonly LayerSnapshots _layers = new();
    private readonly SnapshotArrayPools _arrays;
    private readonly FullSnapshotRequest _full = new();

    // What the last step published and for which interest, to publish it again between steps.
    private StepContext? _lastStep;
    private ViewInterest _publishedInterest = ViewInterest.None;

    public PublisherRegistry(SnapshotArrayPools? pools = null, GameStateChannel? gameState = null)
    {
        _pool = new PublicationPool(gameState ?? new GameStateChannel());
        _writer = new PublicationWriter(_pool);
        _arrays = pools ?? new SnapshotArrayPools();
    }

    /// <summary>
    /// The step a created or loaded game stands at before running any, so that it can be published between steps.
    /// </summary>
    public void StandAt(in StepContext lastStep) => _lastStep = lastStep;

    /// <summary>Where the main thread takes the publications from.</summary>
    public ISimulationView View => _pool;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> if a publisher with the same id is already registered, and
    /// <see cref="ArgumentException"/> if it has none.
    /// </summary>
    public void Register(IStatePublisher publisher)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(publisher.PublisherId, nameof(publisher));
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
    public void Register(IDailyLayerSource source) => _layers.Register(source);

    /// <summary>
    /// Publishes the last step again, between two steps, if the view has changed its interest since: a paused game
    /// runs no phase 7. It carries the state only, and no events or chunks, which that step already delivered. A
    /// <see cref="FullSnapshot"/> the view asks for is built here and nowhere else. Returns false if there was nothing
    /// to publish. It belongs to the simulation thread.
    /// </summary>
    public bool PublishBetweenSteps()
    {
        if (_lastStep is not { } last)
        {
            return false;
        }

        var interest = _pool.Interest;
        if (_full.IsUnmet(interest, _pool.TakeFullSnapshotRelease()))
        {
            _full.Meet(BuildFullSnapshot(in last));
        }
        else if (ReferenceEquals(interest, _publishedInterest) && !_pool.HoldsUnsent)
        {
            return false;
        }

        _writer.StateOnly = true;
        try
        {
            Write(in last, interest);
        }
        finally
        {
            // Also when a publisher throws: the steps that follow would lose their events and chunks.
            _writer.StateOnly = false;
        }

        return true;
    }

    public void Publish(in StepContext context)
    {
        if (context.ClosesDay)
        {
            _layers.Discard();
        }

        _lastStep = context;
        Write(in context, _pool.Interest);
    }

    // The interest is read once per publication, so that the whole of it is built for the same one.
    private void Write(in StepContext context, ViewInterest interest)
    {
        var publish = new PublishContext(context, ToolRegionChunks: interest.ToolRegionChunks);
        if (!_pool.Open(context.Step, context.Date, interest.ToolRegionChunks))
        {
            _full.BufferLeft();
        }

        CallPublishers(in publish);

        _layers.Share(interest, context.Step, _writer);
        if (_full.Pending is { } snapshot)
        {
            _writer.Share(snapshot);
        }

        _publishedInterest = interest;
        _pool.Submit();

        // A buffer that stays loses what it shares if the next step is merged into it: share it again then.
        if (_pool.HoldsUnsent)
        {
            _full.Waits();
        }
        else
        {
            _full.Delivered();
        }
    }

    private void CallPublishers(in PublishContext context)
    {
        foreach (var publisher in _publishers)
        {
            _writer.PublisherId = publisher.PublisherId;
            publisher.Publish(in context, _writer);
        }
    }

    private FullSnapshot BuildFullSnapshot(in StepContext context)
    {
        var snapshot = new FullSnapshot(context.Step, _arrays);
        var publish = new PublishContext(context, WholeLayers: true);
        _writer.WholeLayers = snapshot.Chunks;
        try
        {
            CallPublishers(in publish);
        }
        finally
        {
            // Also when a publisher throws: the steps that follow would be written into it.
            _writer.WholeLayers = null;
        }

        snapshot.Chunks.SortHeaders();
        _writer.Sent.ThrowIfMissingFrom(snapshot.Chunks.Headers);
        return snapshot;
    }
}
