using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

internal delegate void PublishAction(in PublishContext context, PublicationWriter writer);

internal sealed class FakePublisher(PublishAction body) : IStatePublisher
{
    public string PublisherId => "test.view";

    public void Publish(in PublishContext context, PublicationWriter writer) => body(context, writer);
}

internal static class ViewFakes
{
    public const int StepSeconds = 60;

    public static StepContext ContextOf(long step) =>
        new(step, StepSeconds, default, default, step - 1, default, ClosesDay: false);

    public static PublisherRegistry Registry(PublishAction body)
    {
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher(body));
        return registry;
    }

    /// <summary>Gives back what comes before the first publication of several steps, and takes that one.</summary>
    public static StepPublication TakeMerged(ISimulationView view)
    {
        var publication = Take(view);
        while (publication.FirstStep == publication.Step)
        {
            view.Release(publication);
            publication = Take(view);
        }

        return publication;
    }

    public static StepPublication Take(ISimulationView view)
    {
        Assert.True(view.TryTakeNext(out var publication));
        return publication;
    }
}

/// <summary>A layer of chunks edited step by step, published as its owner would.</summary>
internal sealed class FakeGrid<T>(LayerId layer, int chunkCount)
    where T : unmanaged
{
    private readonly T[][] _values = NewChunks(chunkCount);
    private readonly long[] _versions = new long[chunkCount];

    public LayerId Layer { get; } = layer;

    public void Edit(long step, int chunk, int cell, T value)
    {
        _values[chunk][cell] = value;
        _versions[chunk] = step;
    }

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        for (var chunk = 0; chunk < _versions.Length; chunk++)
        {
            if (context.WholeLayers || _versions[chunk] == context.StepContext.Step)
            {
                writer.AddChunk<T>(Layer, chunk, _versions[chunk], _values[chunk]);
            }
        }
    }

    private static T[][] NewChunks(int count)
    {
        var chunks = new T[count][];
        for (var chunk = 0; chunk < count; chunk++)
        {
            chunks[chunk] = new T[ChunkDeltaSet.ValuesPerChunk];
        }

        return chunks;
    }
}

/// <summary>Remembers what the road field asked to draw.</summary>
internal sealed class RecordingRoadTarget : IRoadFieldTarget
{
    public List<int> Written { get; } = [];

    public List<int> Removed { get; } = [];

    public Dictionary<int, RoadFieldTile> Tiles { get; } = [];

    public int Commits { get; private set; }

    public int Calls => Written.Count + Removed.Count + Commits;

    public void WriteTile(int chunkIndex, RoadFieldTile tile)
    {
        Written.Add(chunkIndex);
        Tiles[chunkIndex] = tile;
    }

    public void RemoveTile(int chunkIndex) => Removed.Add(chunkIndex);

    public void CommitTiles() => Commits++;

    public void Clear()
    {
        Written.Clear();
        Removed.Clear();
        Commits = 0;
    }
}
