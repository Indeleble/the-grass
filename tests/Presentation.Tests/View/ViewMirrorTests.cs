using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

public class ViewMirrorTests
{
    private const int Chunks = 12;

    private static readonly LayerId Heights = new(1);
    private static readonly LayerId Zones = new(2);

    [Fact]
    public void AFullSnapshotStartsTheReplica()
    {
        var grid = new FakeGrid<int>(Heights, Chunks);
        grid.Edit(3, chunk: 5, cell: 7, value: 42);
        var registry = Registry(grid.Publish);
        registry.StandAt(ContextOf(9));
        var mirror = Mirror(out var heights, out _);

        registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        Assert.True(registry.PublishBetweenSteps());
        new PublicationConsumer(registry.View, mirror).Consume();

        Assert.Equal(42, heights.Chunk(5)[7]);
        Assert.Equal(3, mirror.ChunkVersion(Heights, 5));
    }

    [Fact]
    public void ChunksOfTheOriginStepOfTheSnapshotOrEarlierAreIgnored()
    {
        var grid = new FakeGrid<int>(Heights, Chunks);
        grid.Edit(4, chunk: 0, cell: 0, value: 40);
        var stale = new int[ChunkDeltaSet.ValuesPerChunk];
        var later = false;
        var registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            if (!later)
            {
                grid.Publish(in context, writer);
                return;
            }

            writer.AddChunk<int>(Heights, 0, 5, stale);
            writer.AddChunk<int>(Heights, 1, 4, stale);
        });
        registry.StandAt(ContextOf(5));
        var mirror = Mirror(out var heights, out _);
        var consumer = new PublicationConsumer(registry.View, mirror);
        registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        registry.PublishBetweenSteps();
        consumer.Consume();

        later = true;
        registry.Publish(ContextOf(6));
        consumer.Consume();

        Assert.Equal(40, heights.Chunk(0)[0]);
        Assert.Equal(4, mirror.ChunkVersion(Heights, 0));
        Assert.Equal(0, mirror.ChunkVersion(Heights, 1));
    }

    [Fact]
    public void RegionLayersAreAppliedWhateverTheirVersionButTheOthersKeepTheOriginFilter()
    {
        var stale = new int[ChunkDeltaSet.ValuesPerChunk];
        var edited = Enumerable.Repeat(7, ChunkDeltaSet.ValuesPerChunk).ToArray();
        var later = false;
        var registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            writer.AddChunk<int>(Heights, 0, 4, stale);
            if (later)
            {
                writer.AddChunk<int>(Heights, 1, 4, stale);
                writer.AddRegionChunk<int>(Zones, 1, 0, edited);
            }
        });
        registry.StandAt(ContextOf(5));
        var heights = new MirrorLayer<int>(Heights, Chunks);
        var zones = new MirrorLayer<int>(Zones, Chunks, ignoresOrigin: true);
        var mirror = new ViewMirror(heights, zones);
        var consumer = new PublicationConsumer(registry.View, mirror);
        registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        registry.PublishBetweenSteps();
        consumer.Consume();

        later = true;
        registry.Publish(ContextOf(6));
        consumer.Consume();

        Assert.Equal(7, zones.Chunk(1)[0]);
        Assert.Equal(0, mirror.ChunkVersion(Heights, 1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheIncrementalReplicaEqualsOneBuiltFromAFullSnapshot(int seed)
    {
        const int Steps = 400;
        var random = new Random(seed);
        var heightsGrid = new FakeGrid<int>(Heights, Chunks);
        var zonesGrid = new FakeGrid<byte>(Zones, Chunks);
        var registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            heightsGrid.Publish(in context, writer);
            zonesGrid.Publish(in context, writer);
            writer.AddEvent(context.StepContext.Step);
        });
        var events = new List<long>();
        var merged = 0;
        var mirror = Mirror(out var heights, out var zones);
        var consumer = new PublicationConsumer(registry.View, mirror, publication =>
        {
            events.AddRange(publication.Events<long>().ToArray());
            merged += publication.FirstStep < publication.Step ? 1 : 0;
        });

        for (var step = 1L; step <= Steps; step++)
        {
            for (var edit = random.Next(4); edit > 0; edit--)
            {
                heightsGrid.Edit(step, random.Next(Chunks), random.Next(ChunkDeltaSet.ValuesPerChunk), random.Next());
                zonesGrid.Edit(step, random.Next(Chunks), random.Next(ChunkDeltaSet.ValuesPerChunk), (byte)step);
            }

            registry.Publish(ContextOf(step));

            // Seldom enough that the buffers run out and steps are merged.
            if (random.Next(100) < 12)
            {
                consumer.Consume();
            }
        }

        consumer.Consume();
        registry.PublishBetweenSteps();
        consumer.Consume();
        var whole = Mirror(out var wholeHeights, out var wholeZones);
        registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        registry.PublishBetweenSteps();
        new PublicationConsumer(registry.View, whole).Consume();

        Assert.True(merged > 0);
        Assert.Equal(Enumerable.Range(1, Steps).Select(step => (long)step), events);
        for (var chunk = 0; chunk < Chunks; chunk++)
        {
            Assert.Equal(wholeHeights.Chunk(chunk).ToArray(), heights.Chunk(chunk).ToArray());
            Assert.Equal(wholeZones.Chunk(chunk).ToArray(), zones.Chunk(chunk).ToArray());
            Assert.Equal(whole.ChunkVersion(Heights, chunk), mirror.ChunkVersion(Heights, chunk));
            Assert.Equal(whole.ChunkVersion(Zones, chunk), mirror.ChunkVersion(Zones, chunk));
        }
    }

    [Fact]
    public void TheVersionOfAChunkIsTheStepOfItsLastEditAndZeroWithoutData()
    {
        var grid = new FakeGrid<int>(Heights, Chunks);
        var registry = Registry(grid.Publish);
        var mirror = Mirror(out _, out _);
        var consumer = new PublicationConsumer(registry.View, mirror);
        grid.Edit(5, chunk: 2, cell: 0, value: 1);

        registry.Publish(ContextOf(5));
        registry.Publish(ContextOf(6));
        consumer.Consume();

        Assert.Equal(5, mirror.ChunkVersion(Heights, 2));
        Assert.Equal(0, mirror.ChunkVersion(Heights, 3));
        Assert.Equal(0, mirror.ChunkVersion(Zones, 2));
    }

    [Theory]
    [InlineData(1, -1)]
    [InlineData(1, Chunks)]
    [InlineData(9, 0)]
    public void AChunkOrLayerThatDoesNotExistIsRejected(int layer, int chunk)
    {
        var mirror = Mirror(out _, out _);

        Assert.Throws<ArgumentOutOfRangeException>(() => mirror.ChunkVersion(new LayerId(layer), chunk));
    }

    [Fact]
    public void ReadingAChunkThatDoesNotExistIsRejected()
    {
        Mirror(out var heights, out _);

        Assert.Throws<ArgumentOutOfRangeException>(() => heights.Chunk(Chunks).ToArray());
    }

    [Fact]
    public void TwoLayersWithTheSameIdAreRejected()
    {
        Assert.Throws<ArgumentException>(
            () => new ViewMirror(new MirrorLayer<int>(Heights, 1), new MirrorLayer<byte>(Heights, 1)));
    }

    [Fact]
    public void TheReplicatedLayersAreCopiedBesideOneThatIsNotReplicated()
    {
        var registry = Registry(WithForeignLayer(1, out var foreign, out var heightsGrid, out var zonesGrid));
        foreign.Edit(1, chunk: 0, cell: 0, value: 9);
        heightsGrid.Edit(1, chunk: 3, cell: 2, value: 42);
        zonesGrid.Edit(1, chunk: 4, cell: 1, value: 7);
        var mirror = Mirror(out var heights, out var zones);
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);

        Assert.Null(Record.Exception(() => mirror.Apply(publication)));
        Assert.Equal(42, heights.Chunk(3)[2]);
        Assert.Equal(7, zones.Chunk(4)[1]);
    }

    [Fact]
    public void ALayerThatIsNotReplicatedRaisesNoChunkApplied()
    {
        var registry = Registry(WithForeignLayer(1, out var foreign, out var heightsGrid, out var zonesGrid));
        foreign.Edit(1, chunk: 0, cell: 0, value: 9);
        heightsGrid.Edit(1, chunk: 3, cell: 0, value: 42);
        zonesGrid.Edit(1, chunk: 4, cell: 0, value: 7);
        var mirror = Mirror(out _, out _);
        var applied = new List<(LayerId, int)>();
        mirror.ChunkApplied += (layer, chunk) => applied.Add((layer, chunk));
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);

        Assert.Null(Record.Exception(() => mirror.Apply(publication)));
        Assert.Equal([(Heights, 3), (Zones, 4)], applied);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFullSnapshotSetsTheSameOriginWithOrWithoutALayerThatIsNotReplicated(bool withForeignLayer)
    {
        const long Origin = 9;
        var values = new int[ChunkDeltaSet.ValuesPerChunk];
        var later = false;
        var registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            if (later)
            {
                writer.AddChunk<int>(Heights, 0, Origin, values);
                writer.AddChunk<int>(Heights, 1, Origin + 1, values);
                return;
            }

            if (withForeignLayer)
            {
                writer.AddChunk<int>(new LayerId(9), 0, Origin, values);
            }

            writer.AddChunk<int>(Heights, 2, 3, values);
        });
        registry.StandAt(ContextOf(Origin));
        var mirror = Mirror(out _, out _);
        registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        Assert.True(registry.PublishBetweenSteps());
        var snapshot = Take(registry.View);

        Assert.Null(Record.Exception(() => mirror.Apply(snapshot)));
        Assert.Equal(3, mirror.ChunkVersion(Heights, 2));

        // The origin is private: it shows in which of the later chunks are still taken.
        later = true;
        registry.Publish(ContextOf(Origin + 1));
        mirror.Apply(Take(registry.View));

        Assert.Equal(0, mirror.ChunkVersion(Heights, 0));
        Assert.Equal(Origin + 1, mirror.ChunkVersion(Heights, 1));
    }

    [Fact]
    public void TheVersionOfALayerThatIsNotReplicatedIsStillRejectedAfterItsChunksArrive()
    {
        var registry = Registry(WithForeignLayer(1, out var foreign, out _, out _));
        foreign.Edit(1, chunk: 0, cell: 0, value: 9);
        var mirror = Mirror(out _, out _);
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);

        Assert.Null(Record.Exception(() => mirror.Apply(publication)));
        Assert.Throws<ArgumentOutOfRangeException>(() => mirror.ChunkVersion(foreign.Layer, 0));
    }

    [Fact]
    public void OnlyThePreviousAndTheCurrentPublicationAreKept()
    {
        var registry = Registry((in PublishContext context, PublicationWriter writer) => { });
        var taken = new List<StepPublication>();
        var consumer = new PublicationConsumer(registry.View, Mirror(out _, out _), taken.Add);
        Assert.Null(consumer.Current);

        registry.Publish(ContextOf(1));
        registry.Publish(ContextOf(2));
        registry.Publish(ContextOf(3));

        Assert.Equal(3, consumer.Consume());
        Assert.Equal(2, consumer.Previous!.Step);
        Assert.Equal(3, consumer.Current!.Step);
        Assert.Throws<InvalidOperationException>(() => taken[0].Step);
        Assert.Equal(0, consumer.Consume());
    }

    [Fact]
    public void AStepPublishedAgainReplacesTheCurrentOneAndKeepsThePrevious()
    {
        var registry = Registry((in PublishContext context, PublicationWriter writer) => { });
        var consumer = new PublicationConsumer(registry.View, Mirror(out _, out _));
        registry.Publish(ContextOf(1));
        registry.Publish(ContextOf(2));
        consumer.Consume();

        registry.View.SetInterest(new ViewInterest([Zones], NeedsFullSnapshot: false));
        registry.PublishBetweenSteps();
        consumer.Consume();

        Assert.Equal(1, consumer.Previous!.Step);
        Assert.Equal(2, consumer.Current!.Step);
    }

    [Fact]
    public void ApplyingAPublicationAllocatesNothing()
    {
        var grid = new FakeGrid<int>(Heights, Chunks);
        grid.Edit(1, chunk: 0, cell: 0, value: 1);
        grid.Edit(1, chunk: 7, cell: 0, value: 1);
        var registry = Registry(grid.Publish);
        var mirror = Mirror(out _, out _);
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        mirror.Apply(publication);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            mirror.Apply(publication);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    // The foreign layer goes first, so that stopping at it would leave the other two uncopied.
    private static PublishAction WithForeignLayer(
        int chunks, out FakeGrid<int> foreign, out FakeGrid<int> heights, out FakeGrid<byte> zones)
    {
        var foreignGrid = foreign = new FakeGrid<int>(new LayerId(9), chunks);
        var heightsGrid = heights = new FakeGrid<int>(Heights, Chunks);
        var zonesGrid = zones = new FakeGrid<byte>(Zones, Chunks);
        return (in PublishContext context, PublicationWriter writer) =>
        {
            foreignGrid.Publish(in context, writer);
            heightsGrid.Publish(in context, writer);
            zonesGrid.Publish(in context, writer);
        };
    }

    private static ViewMirror Mirror(out MirrorLayer<int> heights, out MirrorLayer<byte> zones)
    {
        heights = new MirrorLayer<int>(Heights, Chunks);
        zones = new MirrorLayer<byte>(Zones, Chunks);
        return new ViewMirror(heights, zones);
    }
}
