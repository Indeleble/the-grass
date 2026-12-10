using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Tests.Support;
using Xunit;
using static TheGrass.Simulation.Tests.Publicacion.PublicationFakes;

namespace TheGrass.Simulation.Tests.Publicacion;

public class PublicationShapesTests
{
    private static readonly LayerId Heights = new(1);
    private static readonly LayerId Zones = new(2);

    // Eight buffers, one of them always the simulation's own.
    private const int QueueCapacity = 7;

    [Fact]
    public void An_unchanged_object_is_the_same_instance_in_three_publications()
    {
        var sheet = new FakeSheet();
        var registry = Registry(writer => writer.Share(sheet));

        for (var step = 1; step <= 3; step++)
        {
            registry.Publish(ContextOf(step));
        }

        for (var step = 1; step <= 3; step++)
        {
            Assert.Same(sheet, Assert.Single(Take(registry.View).Shared<FakeSheet>().ToArray()));
        }
    }

    [Fact]
    public void Shared_objects_come_out_in_the_order_they_were_shared_and_are_replaced_by_the_next_step()
    {
        FakeSheet[] sheets = [new FakeSheet(), new FakeSheet(), new FakeSheet()];
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            if (context.StepContext.Step == 1)
            {
                writer.Share(sheets[1]);
                writer.Share(sheets[0]);
            }
            else
            {
                writer.Share(sheets[2]);
            }
        }));

        registry.Publish(ContextOf(1));
        registry.Publish(ContextOf(2));

        Assert.Equal([sheets[1], sheets[0]], Take(registry.View).Shared<FakeSheet>().ToArray());
        Assert.Equal([sheets[2]], Take(registry.View).Shared<FakeSheet>().ToArray());
    }

    [Fact]
    public void A_publication_carries_only_the_dirty_chunks_with_all_their_values_and_the_step_of_their_edit()
    {
        var layer = new FakeLayer(Heights);
        var registry = Registry(layer.Publish);

        layer.Edit(chunk: 7, step: 1, value: 100);
        layer.Edit(chunk: 3, step: 1, value: 200);
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);

        Assert.Equal(
            [new ChunkHeader(Heights, 3, 1), new ChunkHeader(Heights, 7, 1)],
            Identities(publication.Chunks));
        Assert.Equal(Filled(200), Values(publication.Chunks, 0));
        Assert.Equal(Filled(100), Values(publication.Chunks, 1));
    }

    [Fact]
    public void A_step_without_edits_carries_no_chunk()
    {
        var layer = new FakeLayer(Heights);
        var registry = Registry(layer.Publish);

        layer.Edit(chunk: 7, step: 1, value: 100);
        registry.Publish(ContextOf(1));
        registry.Publish(ContextOf(2));

        Assert.Single(Take(registry.View).Chunks.Headers.ToArray());
        Assert.Empty(Take(registry.View).Chunks.Headers.ToArray());
    }

    [Fact]
    public void Chunks_are_published_by_layer_and_chunk_index_whatever_the_order_they_were_written()
    {
        var registry = Registry(writer =>
        {
            writer.AddChunk<int>(Zones, 2, 1, Filled(1));
            writer.AddChunk<int>(Heights, 15_624, 1, Filled(2));
            writer.AddChunk<int>(Zones, 0, 1, Filled(3));
            writer.AddChunk<int>(Heights, 0, 1, Filled(4));
        });

        registry.Publish(ContextOf(1));
        var chunks = Take(registry.View).Chunks;

        Assert.Equal(
            [(Heights, 0), (Heights, 15_624), (Zones, 0), (Zones, 2)],
            chunks.Headers.ToArray().Select(header => (header.Layer, header.ChunkIndex)));
        Assert.Equal([4, 2, 3, 1], Enumerable.Range(0, 4).Select(i => Values(chunks, i)[0]));
    }

    [Fact]
    public void Merged_steps_carry_both_chunks_and_only_the_newest_contents_of_the_repeated_one()
    {
        var layer = new FakeLayer(Heights);
        var registry = Registry(layer.Publish);

        // Fills the queue, so that the following steps merge in the simulation buffer.
        for (var step = 1; step <= QueueCapacity; step++)
        {
            registry.Publish(ContextOf(step));
        }

        layer.Edit(chunk: 5, step: 8, value: 100);
        registry.Publish(ContextOf(8));
        layer.Edit(chunk: 5, step: 9, value: 200);
        layer.Edit(chunk: 1, step: 9, value: 300);
        registry.Publish(ContextOf(9));
        ReleaseAll(registry.View);
        registry.Publish(ContextOf(10));
        var merged = Take(registry.View);

        Assert.Equal(8, merged.FirstStep);
        Assert.Equal(
            [new ChunkHeader(Heights, 1, 9), new ChunkHeader(Heights, 5, 9)],
            Identities(merged.Chunks));
        Assert.Equal(Filled(300), Values(merged.Chunks, 0));
        Assert.Equal(Filled(200), Values(merged.Chunks, 1));
    }

    [Fact]
    public void Layers_of_different_value_types_travel_together()
    {
        var registry = Registry(writer =>
        {
            writer.AddChunk<int>(Heights, 0, 1, Filled(7));
            writer.AddChunk<byte>(Zones, 0, 1, Enumerable.Repeat((byte)9, ChunkDeltaSet.ValuesPerChunk).ToArray());
        });

        registry.Publish(ContextOf(1));
        var chunks = Take(registry.View).Chunks;

        Assert.Equal(7, chunks.Values<int>(chunks.Headers[0])[255]);
        Assert.Equal((byte)9, chunks.Values<byte>(chunks.Headers[1])[255]);
        Assert.Throws<InvalidOperationException>(() => chunks.Values<byte>(chunks.Headers[0]).Length);
    }

    [Theory]
    [InlineData(ChunkDeltaSet.ValuesPerChunk - 1)]
    [InlineData(ChunkDeltaSet.ValuesPerChunk + 1)]
    public void A_chunk_that_does_not_hold_exactly_its_values_is_rejected(int length)
    {
        var registry = Registry(writer => writer.AddChunk<int>(Heights, 0, 1, new int[length]));

        Assert.Throws<ArgumentException>(() => registry.Publish(ContextOf(1)));
    }

    [Fact]
    public void A_layer_cannot_change_the_type_of_its_values()
    {
        var registry = Registry(writer =>
        {
            writer.AddChunk<int>(Heights, 0, 1, Filled(1));
            writer.AddChunk<byte>(Heights, 1, 1, new byte[ChunkDeltaSet.ValuesPerChunk]);
        });

        Assert.Throws<InvalidOperationException>(() => registry.Publish(ContextOf(1)));
    }

    [Fact]
    public void A_pooled_array_returns_when_the_last_publication_that_references_it_is_released_and_not_before()
    {
        var pool = new RecordingPool();
        var snapshot = Photo(pool, 42);
        var registry = Registry(writer => writer.Share(snapshot));

        registry.Publish(ContextOf(1));
        registry.Publish(ContextOf(2));
        var first = Take(registry.View);
        var second = Take(registry.View);
        snapshot.Retire();

        registry.View.Release(first);
        Assert.Empty(pool.Returned);
        Assert.Equal(42, second.Shared<PooledSnapshot<int>>()[0].Values[999]);

        registry.View.Release(second);
        Assert.Single(pool.Returned);
        Assert.Throws<InvalidOperationException>(() => snapshot.Values.Length);
    }

    [Fact]
    public void A_pooled_array_that_its_owner_still_publishes_does_not_return()
    {
        var pool = new RecordingPool();
        var snapshot = Photo(pool, 42);
        var registry = Registry(writer => writer.Share(snapshot));

        for (var step = 1; step <= 20; step++)
        {
            registry.Publish(ContextOf(step));
            ReleaseAll(registry.View);
        }

        Assert.Empty(pool.Returned);
        Assert.Equal(42, snapshot.Values[0]);
    }

    [Fact]
    public void A_retired_snapshot_that_nothing_references_returns_its_array_at_once()
    {
        var pool = new RecordingPool();

        Photo(pool, 1).Retire();

        Assert.Single(pool.Returned);
    }

    [Fact]
    public void A_snapshot_replaced_by_a_merged_step_gives_its_array_back()
    {
        var pool = new RecordingPool();
        PooledSnapshot<int>? current = null;
        var registry = Registry(writer =>
        {
            if (current is not null)
            {
                writer.Share(current);
            }
        });

        // Fills the queue, so that the following steps stay in the simulation buffer.
        for (var step = 1; step <= QueueCapacity; step++)
        {
            registry.Publish(ContextOf(step));
        }

        var old = Photo(pool, 1);
        current = old;
        registry.Publish(ContextOf(QueueCapacity + 1));
        old.Retire();
        Assert.Empty(pool.Returned);

        current = Photo(pool, 2);
        registry.Publish(ContextOf(QueueCapacity + 2));

        Assert.Single(pool.Returned);
    }

    [Fact]
    public void A_retired_snapshot_cannot_be_published_or_retired_again()
    {
        var sheet = new FakeSheet();
        var registry = Registry(writer => writer.Share(sheet));
        sheet.Retire();

        Assert.Throws<InvalidOperationException>(() => registry.Publish(ContextOf(1)));
        Assert.Throws<InvalidOperationException>(sheet.Retire);
    }

    [Fact]
    public void Reading_the_new_shapes_of_a_released_publication_throws()
    {
        var registry = Registry(writer =>
        {
            writer.Share(new FakeSheet());
            writer.AddChunk<int>(Heights, 0, 1, Filled(1));
        });
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        var retained = publication.Chunks;
        var header = retained.Headers[0];

        registry.View.Release(publication);

        Assert.Throws<InvalidOperationException>(() => publication.Shared<FakeSheet>().Length);
        Assert.Throws<InvalidOperationException>(() => publication.Chunks);
        Assert.Throws<InvalidOperationException>(() => retained.Headers.Length);
        Assert.Throws<InvalidOperationException>(() => retained.Values<int>(header).Length);
    }

    [Fact]
    public void Publishing_the_new_shapes_allocates_nothing_once_the_buffers_have_grown()
    {
        var sheet = new FakeSheet();
        var values = Filled(1);
        var registry = Registry(writer =>
        {
            writer.Share(sheet);
            writer.AddChunk<int>(Heights, 15_624, 1, values);
            writer.AddChunk<int>(Heights, 0, 1, values);
        });
        var view = registry.View;

        var bytes = AllocationProbe.SteadyStateBytes(100, pass =>
        {
            registry.Publish(ContextOf(pass + 1));
            view.TryTakeNext(out var publication);
            view.Release(publication!);
        });

        Assert.Equal(0, bytes);
    }

    private static PublisherRegistry Registry(Action<PublicationWriter> publish)
    {
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher(
            "a.owner", (in PublishContext _, PublicationWriter writer) => publish(writer)));
        return registry;
    }

    private static void ReleaseAll(ISimulationView view)
    {
        while (view.TryTakeNext(out var publication))
        {
            view.Release(publication);
        }
    }

    private static PooledSnapshot<int> Photo(RecordingPool pool, int value) =>
        PooledSnapshot.Build<int, int>(pool, 1_000, value, static (span, filled) => span.Fill(filled));

    private static int[] Filled(int value) => [.. Enumerable.Repeat(value, ChunkDeltaSet.ValuesPerChunk)];

    private static ChunkHeader[] Identities(ChunkDeltaSet chunks) =>
        [.. chunks.Headers.ToArray().Select(h => new ChunkHeader(h.Layer, h.ChunkIndex, h.Version))];

    private static int[] Values(ChunkDeltaSet chunks, int position) =>
        chunks.Values<int>(chunks.Headers[position]).ToArray();

    private sealed class FakeSheet : SharedSnapshot;

    // Rents arrays longer than asked, as the shared pool does, and records what comes back.
    private sealed class RecordingPool : ArrayPool<int>
    {
        public List<int[]> Returned { get; } = [];

        public override int[] Rent(int minimumLength) => new int[minimumLength * 2];

        public override void Return(int[] array, bool clearArray = false) => Returned.Add(array);
    }

    // A fake int32 layer that keeps its own dirty chunks, as the owner of a grid layer would (ADR-0008 D7).
    private sealed class FakeLayer(LayerId id)
    {
        private readonly SortedDictionary<int, (long Version, int[] Values)> _dirty = [];

        public void Edit(int chunk, long step, int value) => _dirty[chunk] = (step, Filled(value));

        public void Publish(PublicationWriter writer)
        {
            // Written from the highest index down, so that the order of the publication is its own.
            foreach (var (chunk, edit) in _dirty.Reverse())
            {
                writer.AddChunk<int>(id, chunk, edit.Version, edit.Values);
            }

            _dirty.Clear();
        }
    }
}
