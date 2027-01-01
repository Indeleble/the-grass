using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

public sealed class FullSnapshotTests
{
    private const int ChunkCount = 4;

    private static readonly ViewInterest Everything = new([], true);

    private readonly TrackingPools _pools = new();
    private readonly PublisherRegistry _registry;
    private readonly FakeGrid _terrain = new("fake.terrain", new LayerId(1));
    private readonly FakeGrid _zones = new("fake.zones", new LayerId(2));

    public FullSnapshotTests()
    {
        _registry = new PublisherRegistry(_pools);
        _registry.Register(_zones);
        _registry.Register(_terrain);
    }

    [Fact]
    public void ARequestIsMetBetweenStepsWithEveryChunkAndTheStepItComesFrom()
    {
        var step = PublicationFakes.Step(_registry, 10);
        step.Run();
        Discard();
        _registry.View.SetInterest(Everything);

        Assert.True(_registry.PublishBetweenSteps());

        var publication = PublicationFakes.Take(_registry.View);
        var snapshot = Assert.Single(publication.Shared<FullSnapshot>().ToArray());
        Assert.Equal(11, snapshot.OriginStep);
        Assert.Equal(11, publication.Step);
        Assert.Equal(
            from layer in Enumerable.Range(1, 2)
            from chunk in Enumerable.Range(0, ChunkCount)
            select (new LayerId(layer), chunk),
            snapshot.Chunks.Headers.ToArray().Select(header => (header.Layer, header.ChunkIndex)));
        var last = snapshot.Chunks.Headers[2 * ChunkCount - 1];
        Assert.Equal(FakeGrid.ValueOf(new LayerId(2), ChunkCount - 1), snapshot.Chunks.Values<int>(last)[0]);
        Assert.True(publication.Chunks.Headers.IsEmpty);
    }

    [Fact]
    public void AStepNeverBuildsOne()
    {
        var step = PublicationFakes.Step(_registry, 0);
        _registry.View.SetInterest(Everything);

        step.Run();

        Assert.True(PublicationFakes.Take(_registry.View).Shared<FullSnapshot>().IsEmpty);
        Assert.Equal(0, _terrain.WholeCalls);
        Assert.Equal(0, _pools.Rented);
    }

    [Fact]
    public void ARequestAlreadyMetIsNotBuiltAgain()
    {
        var step = PublicationFakes.Step(_registry, 0);
        step.Run();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();

        Assert.False(_registry.PublishBetweenSteps());
        step.Run();
        Assert.False(_registry.PublishBetweenSteps());

        Assert.Equal(1, _terrain.WholeCalls);
    }

    [Fact]
    public void ANewRequestAfterTheViewStoppedAskingBuildsAnother()
    {
        PublicationFakes.Step(_registry, 0).Run();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        _registry.View.SetInterest(ViewInterest.None);
        _registry.PublishBetweenSteps();
        _registry.View.SetInterest(Everything);

        _registry.PublishBetweenSteps();

        Assert.Equal(2, _terrain.WholeCalls);
    }

    // CA-H059-1: a view that leaves and the one that replaces it declare their interests with nothing published between.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARequestReleasedAndMadeAgain_IsMetAgain(bool aStepRunsBetween)
    {
        var step = PublicationFakes.Step(_registry, 0);
        step.Run();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        Discard();

        _registry.View.SetInterest(ViewInterest.None);
        if (aStepRunsBetween)
        {
            step.Run();
            Discard();
        }

        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();

        Assert.Equal(1, Assert.Single(TakeAll()).Shared<FullSnapshot>().Length);
        Assert.Equal(2, _terrain.WholeCalls);
    }

    [Fact]
    public void AChunkEditedLaterCarriesAVersionAfterTheOrigin()
    {
        var step = PublicationFakes.Step(_registry, 10);
        step.Run();
        Discard();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        var origin = PublicationFakes.Take(_registry.View).Shared<FullSnapshot>()[0].OriginStep;
        _terrain.Edit(chunk: 3, atStep: 12);

        step.Run();

        var header = PublicationFakes.Take(_registry.View).Chunks.Headers[0];
        Assert.Equal(3, header.ChunkIndex);
        Assert.True(header.Version > origin);
    }

    [Fact]
    public void ItsArraysGoBackWhenTheViewLetsGoOfIt()
    {
        PublicationFakes.Step(_registry, 0).Run();
        Discard();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        var publication = PublicationFakes.Take(_registry.View);
        var snapshot = publication.Shared<FullSnapshot>()[0];
        Assert.True(_pools.Outstanding > 0);

        _registry.View.Release(publication);

        Assert.Equal(0, _pools.Outstanding);
        Assert.Throws<InvalidOperationException>(() => snapshot.Chunks.Headers.Length);
    }

    [Fact]
    public void ItIsNotLostWhenTheViewHasNoBufferToSpare()
    {
        PublishMoreStepsThanBuffers();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        PublicationFakes.Step(_registry, 10).Run();
        foreach (var publication in TakeAll())
        {
            _registry.View.Release(publication);
        }

        PublicationFakes.Step(_registry, 11).Run();

        Assert.Single(TakeAll().SelectMany(p => p.Shared<FullSnapshot>().ToArray()));
        Assert.Equal(1, _terrain.WholeCalls);
    }

    // CA-H022-4: it left with the buffer the view gave back, so the next step does not send it again.
    [Fact]
    public void WhenItLeavesWithoutAStep_ItIsNotSentTwice()
    {
        PublishMoreStepsThanBuffers();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        Discard();

        PublicationFakes.Step(_registry, 10).Run();

        Assert.True(Assert.Single(TakeAll()).Shared<FullSnapshot>().IsEmpty);
    }

    // CA-H022-4
    [Fact]
    public void ARequestMadeAfterTheEarlierOneLeft_IsNotTakenForIt()
    {
        PublishMoreStepsThanBuffers();
        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();
        _registry.View.SetInterest(ViewInterest.None);
        _registry.PublishBetweenSteps();
        Discard();

        _registry.View.SetInterest(Everything);
        _registry.PublishBetweenSteps();

        Assert.Equal(1, Assert.Single(TakeAll()).Shared<FullSnapshot>().Length);
        Assert.Equal(2, _terrain.WholeCalls);
    }

    [Fact]
    public void ALoadedGameIsPublishedBeforeItsFirstStep()
    {
        _registry.StandAt(PublicationFakes.ContextOf(500));
        _registry.View.SetInterest(Everything);

        Assert.True(_registry.PublishBetweenSteps());

        Assert.Equal(500, PublicationFakes.Take(_registry.View).Shared<FullSnapshot>()[0].OriginStep);
    }

    [Fact]
    public void AskingForItChangesNothingThatIsComputed()
    {
        var without = new List<StepContext>();
        var with = new List<StepContext>();
        var quiet = PublicationFakes.Step(new PublisherRegistry(), 0, new RecordingProcess(without));
        var asking = PublicationFakes.Step(_registry, 0, new RecordingProcess(with));
        _registry.View.SetInterest(Everything);

        for (var i = 0; i < 3; i++)
        {
            quiet.Run();
            asking.Run();
            _registry.PublishBetweenSteps();
        }

        Assert.Equal(without.Select(c => (c.Step, c.Date)), with.Select(c => (c.Step, c.Date)));
    }

    private void PublishMoreStepsThanBuffers()
    {
        var step = PublicationFakes.Step(_registry, 0);
        for (var i = 0; i < 10; i++)
        {
            step.Run();
        }
    }

    // Until there are none: giving one back may bring the one that was waiting for a buffer.
    private void Discard()
    {
        while (_registry.View.TryTakeNext(out var publication))
        {
            _registry.View.Release(publication);
        }
    }

    private List<StepPublication> TakeAll()
    {
        var taken = new List<StepPublication>();
        while (_registry.View.TryTakeNext(out var publication))
        {
            taken.Add(publication);
        }

        return taken;
    }

    private sealed class FakeGrid(string id, LayerId layer) : IStatePublisher
    {
        private readonly List<(int Chunk, long Version)> _dirty = [];

        public string PublisherId { get; } = id;

        public int WholeCalls { get; private set; }

        public static int ValueOf(LayerId layer, int chunk) => (layer.Value * 100) + chunk;

        public void Edit(int chunk, long atStep) => _dirty.Add((chunk, atStep));

        public void Publish(in PublishContext context, PublicationWriter writer)
        {
            if (context.WholeLayers)
            {
                WholeCalls++;
                for (var chunk = ChunkCount - 1; chunk >= 0; chunk--)
                {
                    Add(writer, chunk, 1);
                }

                return;
            }

            foreach (var (chunk, version) in _dirty)
            {
                Add(writer, chunk, version);
            }

            _dirty.Clear();
        }

        private void Add(PublicationWriter writer, int chunk, long version)
        {
            var values = new int[ChunkDeltaSet.ValuesPerChunk];
            Array.Fill(values, ValueOf(layer, chunk));
            writer.AddChunk<int>(layer, chunk, version, values);
        }
    }

    private sealed class TrackingPools : SnapshotArrayPools
    {
        private readonly Dictionary<Type, object> _pools = [];

        public int Rented { get; private set; }

        public int Outstanding { get; private set; }

        public override ArrayPool<T> ArraysOf<T>()
        {
            if (!_pools.TryGetValue(typeof(T), out var pool))
            {
                pool = new TrackingPool<T>(this);
                _pools.Add(typeof(T), pool);
            }

            return (ArrayPool<T>)pool;
        }

        private sealed class TrackingPool<T>(TrackingPools owner) : ArrayPool<T>
        {
            public override T[] Rent(int minimumLength)
            {
                owner.Rented++;
                owner.Outstanding++;
                return new T[minimumLength];
            }

            public override void Return(T[] array, bool clearArray = false) => owner.Outstanding--;
        }
    }
}
