using System;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

/// <summary>Many chunks of a layer written at once (publicacion 020).</summary>
public sealed class ChunkBatchTests
{
    private const int BatchSize = 1_000;

    private static readonly LayerId Lower = new(1);
    private static readonly LayerId Upper = new(2);

    private readonly PublisherRegistry _registry = new();

    [Fact]
    public void ABatch_IsReadAsItsChunksWrittenOneByOne()
    {
        _registry.Register(new FakePublisher("a.batch", (in PublishContext context, PublicationWriter writer) =>
        {
            // The upper layer first: the headers are still by layer and chunk.
            AddBatch(writer, Upper, context.StepContext.Step);
            AddBatch(writer, Lower, context.StepContext.Step);
        }));

        _registry.Publish(PublicationFakes.ContextOf(1));

        AssertBatches(PublicationFakes.Take(_registry.View).Chunks, version: 1);
    }

    [Fact]
    public void ABatchMergedIntoAnEarlierOne_ReplacesTheChunksTheyShare()
    {
        _registry.Register(new FakePublisher("a.batch", (in PublishContext context, PublicationWriter writer) =>
        {
            var step = context.StepContext.Step;
            if (step == LastStep)
            {
                AddBatch(writer, Lower, step);
                AddBatch(writer, Upper, step);
            }
            else if (step == LastStep - 1)
            {
                writer.AddChunk<int>(Lower, BatchSize - 1, step, new int[ChunkDeltaSet.ValuesPerChunk]);
                writer.AddChunk<int>(Lower, BatchSize, step, new int[ChunkDeltaSet.ValuesPerChunk]);
            }
        }));

        // The view takes nothing, so the last steps are merged.
        for (var step = 1; step <= LastStep; step++)
        {
            _registry.Publish(PublicationFakes.ContextOf(step));
        }

        while (_registry.View.TryTakeNext(out var earlier))
        {
            _registry.View.Release(earlier);
        }

        _registry.Publish(PublicationFakes.ContextOf(LastStep + 1));

        var chunks = PublicationFakes.Take(_registry.View).Chunks;
        var headers = chunks.Headers.ToArray();
        Assert.Equal((2 * BatchSize) + 1, headers.Length);
        Assert.Equal(new ChunkHeader(Lower, BatchSize, LastStep - 1), headers[BatchSize]);
        Assert.Equal(new ChunkHeader(Lower, BatchSize - 1, LastStep), headers[BatchSize - 1]);
        Assert.Equal(ValueOf(BatchSize - 1, 0), chunks.Values<int>(headers[BatchSize - 1])[0]);
    }

    [Fact]
    public void ABatchOfAFullSnapshot_GoesIntoIt()
    {
        _registry.Register(new FakePublisher("a.batch", (in PublishContext context, PublicationWriter writer) =>
        {
            if (context.WholeLayers)
            {
                AddBatch(writer, Lower, 5);
                AddBatch(writer, Upper, 5);
            }
        }));
        _registry.StandAt(PublicationFakes.ContextOf(5));
        _registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));

        _registry.PublishBetweenSteps();

        AssertBatches(PublicationFakes.Take(_registry.View).Shared<FullSnapshot>()[0].Chunks, version: 5);
    }

    [Fact]
    public void ABatch_IsNotWrittenAgainWhenAStepIsPublishedAgain()
    {
        _registry.Register(new FakePublisher("a.batch", (in PublishContext _, PublicationWriter writer) =>
            AddBatch(writer, Lower, 1)));
        _registry.Publish(PublicationFakes.ContextOf(1));
        _registry.View.Release(PublicationFakes.Take(_registry.View));
        _registry.View.SetInterest(new ViewInterest([Lower], NeedsFullSnapshot: false));

        Assert.True(_registry.PublishBetweenSteps());

        Assert.True(PublicationFakes.Take(_registry.View).Chunks.Headers.IsEmpty);
    }

    // More than the buffers there are.
    private const int LastStep = 12;

    private static int ValueOf(int chunk, int at) => (chunk * ChunkDeltaSet.ValuesPerChunk) + at + 1;

    private static void AddBatch(PublicationWriter writer, LayerId layer, long version) =>
        writer.AddChunks<int>(
            layer,
            Enumerable.Range(0, BatchSize).Select(chunk => new ChunkEdit(chunk, version)).ToArray(),
            new PooledPartitionRunner(4),
            (chunk, values) =>
            {
                for (var at = 0; at < values.Length; at++)
                {
                    values[at] = ValueOf(chunk, at);
                }
            });

    private static void AssertBatches(ChunkDeltaSet chunks, long version)
    {
        Assert.Equal(
            from layer in new[] { Lower, Upper }
            from chunk in Enumerable.Range(0, BatchSize)
            select new ChunkHeader(layer, chunk, version),
            chunks.Headers.ToArray());
        foreach (var header in chunks.Headers)
        {
            var values = chunks.Values<int>(header);
            Assert.Equal(ValueOf(header.ChunkIndex, 0), values[0]);
            Assert.Equal(ValueOf(header.ChunkIndex, values.Length - 1), values[^1]);
        }
    }
}
